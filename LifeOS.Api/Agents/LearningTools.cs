using System.ComponentModel; // [Description]: il testo che spiega a Claude a cosa serve uno strumento
using LifeOS.Api.Data;        // LifeOSDbContext (il database)
using LifeOS.Api.Models;      // Course, StudySession, PendingAction
using LifeOS.Api.Services;    // PendingActionService
using Microsoft.EntityFrameworkCore;

namespace LifeOS.Api.Agents;

/// <summary>
/// Gli "strumenti" dell'agente Apprendimento: leggono SOLO le tabelle Courses e StudySessions
/// (CLAUDE.md §6). I conti (ore fatte, percentuale, minuti per corso) li fa il codice, non l'IA (§12.1).
/// Le scritture sono solo proposte: diventano reali quando l'utente preme Conferma (§12.1 regola 2).
/// </summary>
public class LearningTools(LifeOSDbContext db, PendingActionService pending)
{
    /// <summary>Le proposte di modifica create durante questa richiesta (le legge LearningAgent).</summary>
    public List<PendingAction> Proposals { get; } = [];

    // ─── 1. LETTURA ───

    /// <summary>Elenco dei corsi con le ore già studiate e quanto manca.</summary>
    [Description("Elenco dei corsi dell'utente: id, titolo, argomento, piattaforma, ore totali, ore già studiate, percentuale completata, se è finito.")]
    public async Task<object> GetCourses()
    {
        var courses = await db.Courses.Include(c => c.Sessions).OrderBy(c => c.Title).ToListAsync();
        if (courses.Count == 0)
            return new { courses = Array.Empty<object>(), note = "Nessun corso salvato. Se l'utente ne sta seguendo uno, proponi di aggiungerlo con ProposeCourse." };

        return new
        {
            courses = courses.Select(c =>
            {
                // Ore studiate = somma dei minuti effettivi delle sessioni completate.
                var hoursDone = StudiedMinutes(c.Sessions) / 60.0;
                return new
                {
                    c.Id, c.Title, c.Topic, c.Platform, c.TotalHours,
                    hoursDone = Math.Round(hoursDone, 1),
                    percentDone = c.TotalHours > 0 ? Math.Min(100, (int)Math.Round(hoursDone / c.TotalHours * 100)) : (int?)null,
                    hoursLeft = Math.Round(Math.Max(0, c.TotalHours - hoursDone), 1),
                    c.IsCompleted
                };
            })
        };
    }

    /// <summary>Quanto ha studiato l'utente in un periodo, in totale e per corso.</summary>
    [Description("Quanto ha studiato l'utente tra due date (incluse): minuti totali, numero di sessioni e minuti per corso. Per 'questa settimana' o 'questo mese' calcola tu le date a partire da oggi.")]
    public async Task<object> GetStudySummary(
        [Description("Data di inizio, formato yyyy-MM-dd")] DateOnly from,
        [Description("Data di fine (inclusa), formato yyyy-MM-dd")] DateOnly to)
    {
        if (to < from) return new { error = "La data di fine è prima di quella di inizio." };

        // Fine inclusa: prendiamo tutto fino all'inizio del giorno dopo.
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var sessions = await db.StudySessions.Include(s => s.Course)
            .Where(s => s.IsCompleted && s.ScheduledStart >= start && s.ScheduledStart < end)
            .ToListAsync();

        return new
        {
            from, to,
            totalMinutes = StudiedMinutes(sessions),
            sessions = sessions.Count,
            byCourse = sessions.GroupBy(s => s.Course.Title)
                .Select(g => new { course = g.Key, minutes = StudiedMinutes(g) })
                .OrderByDescending(x => x.minutes)
        };
    }

    // ─── 2. PROPOSTE (non salvano nulla: serve il pulsante Conferma) ───

    /// <summary>PROPONE di aggiungere un corso.</summary>
    [Description("PROPONE di aggiungere un corso che l'utente sta seguendo. Non salva nulla: all'utente compare un pulsante Conferma. Chiedi i dati che mancano invece di inventarli.")]
    public async Task<object> ProposeCourse(
        [Description("Titolo del corso")] string title,
        [Description("Argomento, per esempio Docker, inglese, statistica")] string topic,
        [Description("Piattaforma, per esempio Udemy, Coursera, università, libro")] string platform,
        [Description("Durata totale del corso in ore (maggiore di 0)")] double totalHours)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(topic) || string.IsNullOrWhiteSpace(platform))
            return new { error = "Servono titolo, argomento e piattaforma." };
        if (totalHours is <= 0 or > 1000)
            return new { error = "La durata deve essere tra 0 e 1000 ore." };
        // Stessi limiti delle colonne del database (LifeOSDbContext).
        // Titolo max 200 (il DB ne accetta 300): così il riassunto della proposta resta sotto i 500 caratteri di PendingAction.Summary.
        if (title.Length > 200 || topic.Length > 100 || platform.Length > 100)
            return new { error = "Titolo (max 200), argomento e piattaforma (max 100) troppo lunghi." };

        Proposals.Add(await pending.ProposeCourseAsync(title.Trim(), topic.Trim(), platform.Trim(), totalHours));
        return new { proposed = true, note = "Proposta creata, NON ancora salvata: l'utente deve premere Conferma. Non dire che è stato salvato." };
    }

    /// <summary>PROPONE di registrare una sessione di studio già fatta.</summary>
    [Description("PROPONE di registrare una sessione di studio GIÀ FATTA su un corso esistente (l'id lo trovi con GetCourses). Non salva nulla: all'utente compare un pulsante Conferma.")]
    public async Task<object> ProposeStudySession(
        [Description("Id del corso, da GetCourses")] int courseId,
        [Description("Giorno della sessione, formato yyyy-MM-dd (oggi se non lo dice)")] DateOnly date,
        [Description("Minuti studiati (da 1 a 720)")] int minutes,
        [Description("Note facoltative, per esempio l'argomento della lezione")] string? notes = null)
    {
        var course = await db.Courses.FindAsync(courseId);
        if (course is null) return new { error = "Corso non trovato: controlla l'id con GetCourses." };
        if (minutes is < 1 or > 720) return new { error = "I minuti devono essere tra 1 e 720." };
        if (notes?.Length > 500) return new { error = "Le note possono avere al massimo 500 caratteri." };
        if (date > DateOnly.FromDateTime(DateTime.Today)) return new { error = "La sessione non può essere nel futuro: registra solo lo studio già fatto." };

        // Orario non noto: mezzogiorno del giorno indicato, così il giorno resta giusto in ogni fuso.
        Proposals.Add(await pending.ProposeStudySessionAsync(course.Id, course.Title, date.ToDateTime(new TimeOnly(12, 0)), minutes, notes));
        return new { proposed = true, note = "Proposta creata, NON ancora salvata: l'utente deve premere Conferma. Non dire che è stato salvato." };
    }

    // ─── 3. CALCOLI COMUNI ───

    /// <summary>Minuti studiati: quelli effettivi se ci sono, altrimenti quelli previsti; solo sessioni completate.</summary>
    public static int StudiedMinutes(IEnumerable<StudySession> sessions) =>
        sessions.Where(s => s.IsCompleted).Sum(s => s.ActualMinutes ?? s.PlannedMinutes);
}
