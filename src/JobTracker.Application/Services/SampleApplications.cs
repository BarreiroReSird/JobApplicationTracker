using System.Text;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Services;

public static class SampleApplications
{
    public static List<JobApplication> Create(DateTimeOffset? now = null)
    {
        var today = new DateTimeOffset((now ?? DateTimeOffset.UtcNow).UtcDateTime.Date, TimeSpan.Zero);
        var apps = new List<JobApplication>();

        // Considering: saved but not applied yet.
        apps.Add(Make(today, "Pied Piper", "Product Manager", WorkModel.Hybrid, "Lisboa", "LinkedIn",
            "Product strategy, SQL, Figma", "4500 - 5500", "5000", "Strong match, waiting for the application window to open.",
            appliedDaysAgo: 4, followUpDays: 10, contractMonths: 12, considering: true));
        apps.Add(Make(today, "Hooli", "UX Designer", WorkModel.Remote, "Remote", "Referral",
            "Figma, Design systems, Prototyping", "3800 - 4600", "4200", "Referred by a former colleague.",
            appliedDaysAgo: 2, followUpDays: 12, contractMonths: 12, considering: true));

        // Applied: waiting for a response.
        apps.Add(Make(today, "Stark Industries", "Frontend Developer", WorkModel.Remote, "Remote", "Indeed",
            "React, TypeScript, Tailwind", "3000 - 3800", "3400", "Applied through the careers portal.",
            appliedDaysAgo: 4, followUpDays: 3, contractMonths: 12));
        apps.Add(Make(today, "Wayne Enterprises", "Backend Engineer", WorkModel.Hybrid, "Porto", "LinkedIn",
            ".NET, C#, SQL Server", "3200 - 4000", "3600", "Good salary band for the role.",
            appliedDaysAgo: 7, followUpDays: 6, contractMonths: 12));
        apps.Add(Make(today, "Wonka Industries", "Data Analyst", WorkModel.OnSite, "Braga", "Referral",
            "SQL, Power BI, Python", "2600 - 3400", "3000", "Referred by a friend who works there.",
            appliedDaysAgo: 11, followUpDays: 9, contractMonths: 12));
        apps.Add(Make(today, "Cyberdyne Systems", "DevOps Engineer", WorkModel.Remote, "Remote", "Company website",
            "Kubernetes, Terraform, Azure", "3400 - 4200", "3800", "Found through their engineering blog.",
            appliedDaysAgo: 14, followUpDays: 11, contractMonths: 12));
        apps.Add(Make(today, "Tyrell Corporation", "QA Engineer", WorkModel.Hybrid, "Lisboa", "LinkedIn",
            "Playwright, Cypress, SQL", "2800 - 3600", "3200", "Testing-focused role, good fit.",
            appliedDaysAgo: 18, followUpDays: 13, contractMonths: 12));
        apps.Add(Make(today, "Oscorp", "React Developer", WorkModel.Remote, "Remote", "Indeed",
            "React, Redux, Jest", "2900 - 3700", "3300", "Still within the normal response window.",
            appliedDaysAgo: 21, followUpDays: 14, contractMonths: 12));

        // Interview: active processes with recorded rounds.
        var acme = Make(today, "Acme", ".NET Developer", WorkModel.Remote, "Remote", "LinkedIn",
            ".NET, C#, Azure, SQL", "2800 - 3600", "3400", "Third round scheduled.",
            appliedDaysAgo: 24, followUpDays: -2, contractMonths: 12);
        acme.UpdateStatus(ApplicationStatus.Interview, "Recruiter screen went well", today.AddDays(-13));
        acme.AddInterview(1, today.AddDays(-11));
        acme.AddInterview(2, today.AddDays(-4));
        acme.AddInterview(3, today.AddDays(3));
        apps.Add(acme);

        var globex = Make(today, "Globex", "Full Stack Developer", WorkModel.Hybrid, "Porto", "Company website",
            "React, Node.js, PostgreSQL", "3200 - 4000", "3600", "Two rounds done, waiting for feedback.",
            appliedDaysAgo: 19, followUpDays: 1, contractMonths: 12);
        globex.UpdateStatus(ApplicationStatus.Interview, "Technical interview scheduled", today.AddDays(-10));
        globex.AddInterview(1, today.AddDays(-8));
        globex.AddInterview(2, today.AddDays(-2));
        apps.Add(globex);

        var initech = Make(today, "Initech", "Python Developer", WorkModel.Remote, "Remote", "LinkedIn",
            "Python, Django, AWS", "3000 - 3800", "3400", "First interview done.",
            appliedDaysAgo: 12, followUpDays: 2, contractMonths: 12);
        initech.UpdateStatus(ApplicationStatus.Interview, "Phone screen completed", today.AddDays(-5));
        initech.AddInterview(1, today.AddDays(-3));
        apps.Add(initech);

        var umbrella = Make(today, "Umbrella", "Cloud Engineer", WorkModel.OnSite, "Lisboa", "Referral",
            "AWS, Terraform, Ansible", "3500 - 4300", "3900", "Second round this week.",
            appliedDaysAgo: 26, followUpDays: 0, contractMonths: 24);
        umbrella.UpdateStatus(ApplicationStatus.Interview, "Strong first round", today.AddDays(-17));
        umbrella.AddInterview(1, today.AddDays(-15));
        umbrella.AddInterview(2, today.AddDays(-7));
        apps.Add(umbrella);

        var soylent = Make(today, "Soylent", "Mobile Developer", WorkModel.Hybrid, "Coimbra", "Indeed",
            "Swift, Kotlin, SwiftUI", "3100 - 3900", "3500", "iOS role, one round done.",
            appliedDaysAgo: 10, followUpDays: 4, contractMonths: 12);
        soylent.UpdateStatus(ApplicationStatus.Interview, "Intro call done", today.AddDays(-4));
        soylent.AddInterview(1, today.AddDays(-1));
        apps.Add(soylent);

        var vandelay = Make(today, "Vandelay Industries", "Software Engineer", WorkModel.Remote, "Remote", "LinkedIn",
            "Go, PostgreSQL, gRPC", "3300 - 4100", "3700", "Final round coming up.",
            appliedDaysAgo: 30, followUpDays: -1, contractMonths: 12);
        vandelay.UpdateStatus(ApplicationStatus.Interview, "Moving fast through rounds", today.AddDays(-21));
        vandelay.AddInterview(1, today.AddDays(-19));
        vandelay.AddInterview(2, today.AddDays(-12));
        vandelay.AddInterview(3, today.AddDays(-6));
        apps.Add(vandelay);

        var massdyn = Make(today, "Mass Dynamics", "Backend Engineer", WorkModel.OnSite, "Lisboa", "Company website",
            ".NET, RabbitMQ, Redis", "3400 - 4200", "3800", "In interview stage, no rounds logged yet.",
            appliedDaysAgo: 16, followUpDays: 5, contractMonths: 12);
        massdyn.UpdateStatus(ApplicationStatus.Interview, "Recruiter confirmed next steps", today.AddDays(-9));
        apps.Add(massdyn);

        // Rejected: some after interviews, some without response.
        var hooliDev = Make(today, "Hooli", "Junior Developer", WorkModel.Hybrid, "Lisboa", "LinkedIn",
            "JavaScript, React", "2400 - 3000", "2800", "Junior role, nice team.",
            appliedDaysAgo: 28, followUpDays: -20, contractMonths: 12);
        hooliDev.UpdateStatus(ApplicationStatus.Rejected, "Position filled internally", today.AddDays(-6));
        apps.Add(hooliDev);

        var starkQa = Make(today, "Stark Industries", "QA Analyst", WorkModel.OnSite, "Porto", "Indeed",
            "Selenium, Java, SQL", "2500 - 3200", "2900", "One technical screen done.",
            appliedDaysAgo: 35, followUpDays: -18, contractMonths: 12);
        starkQa.UpdateStatus(ApplicationStatus.Interview, "Screen scheduled", today.AddDays(-20));
        starkQa.AddInterview(1, today.AddDays(-18));
        starkQa.UpdateStatus(ApplicationStatus.Rejected, "Did not pass the technical screen", today.AddDays(-10));
        apps.Add(starkQa);

        var wayneData = Make(today, "Wayne Enterprises", "Data Analyst", WorkModel.Hybrid, "Lisboa", "Referral",
            "SQL, Tableau, Excel", "2700 - 3400", "3100", "Two rounds, strong process.",
            appliedDaysAgo: 42, followUpDays: -22, contractMonths: 12);
        wayneData.UpdateStatus(ApplicationStatus.Interview, "First round done", today.AddDays(-30));
        wayneData.AddInterview(1, today.AddDays(-28));
        wayneData.AddInterview(2, today.AddDays(-16));
        wayneData.UpdateStatus(ApplicationStatus.Rejected, "Chose another candidate", today.AddDays(-8));
        apps.Add(wayneData);

        var cyberFrontend = Make(today, "Cyberdyne Systems", "Frontend Developer", WorkModel.Remote, "Remote", "LinkedIn",
            "Vue.js, TypeScript, SCSS", "2900 - 3600", "3300", "Never heard back.",
            appliedDaysAgo: 50, followUpDays: -30, contractMonths: 12);
        cyberFrontend.UpdateStatus(ApplicationStatus.Rejected, "Automatic rejection email", today.AddDays(-25));
        apps.Add(cyberFrontend);

        var tyrellSupport = Make(today, "Tyrell Corporation", "Support Engineer", WorkModel.OnSite, "Braga", "Indeed",
            "REST APIs, SQL, Bash", "2300 - 2900", "2700", "Interview went well but they paused hiring.",
            appliedDaysAgo: 38, followUpDays: -24, contractMonths: 6);
        tyrellSupport.UpdateStatus(ApplicationStatus.Interview, "Onsite interview done", today.AddDays(-22));
        tyrellSupport.AddInterview(1, today.AddDays(-20));
        tyrellSupport.UpdateStatus(ApplicationStatus.Rejected, "Hiring freeze", today.AddDays(-12));
        apps.Add(tyrellSupport);

        // Ghosted: no response after follow-ups.
        var oscorpIntern = Make(today, "Oscorp", "Software Intern", WorkModel.Hybrid, "Lisboa", "LinkedIn",
            "C#, ASP.NET", "1200 - 1600", "1400", "Internship listing, no reply.",
            appliedDaysAgo: 55, followUpDays: -40, contractMonths: 6);
        oscorpIntern.UpdateStatus(ApplicationStatus.Ghosted, "No response after two follow-ups", today.AddDays(-30));
        apps.Add(oscorpIntern);

        var vandelayQa = Make(today, "Vandelay Industries", "Junior QA", WorkModel.Remote, "Remote", "Indeed",
            "Manual testing, SQL", "1800 - 2400", "2200", "Ghosted after the first interview.",
            appliedDaysAgo: 48, followUpDays: -33, contractMonths: 6);
        vandelayQa.UpdateStatus(ApplicationStatus.Interview, "Intro call done", today.AddDays(-34));
        vandelayQa.AddInterview(1, today.AddDays(-32));
        vandelayQa.UpdateStatus(ApplicationStatus.Ghosted, "Stopped replying after round 1", today.AddDays(-20));
        apps.Add(vandelayQa);

        var soylentData = Make(today, "Soylent", "Data Entry Clerk", WorkModel.OnSite, "Coimbra", "Company website",
            "Excel, SQL", "1400 - 1900", "1700", "Very old application, clearly dead.",
            appliedDaysAgo: 75, followUpDays: -60, contractMonths: 6);
        soylentData.UpdateStatus(ApplicationStatus.Ghosted, "Marked as ghosted after 60 days", today.AddDays(-45));
        apps.Add(soylentData);

        // Hired: full process completed.
        var acmeSenior = Make(today, "Acme", "Senior .NET Developer", WorkModel.Remote, "Remote", "LinkedIn",
            ".NET, C#, Azure, Kubernetes", "3800 - 4800", "4400", "Offer accepted.",
            appliedDaysAgo: 60, followUpDays: -30, contractMonths: 24);
        acmeSenior.UpdateStatus(ApplicationStatus.Interview, "Process started", today.AddDays(-45));
        acmeSenior.AddInterview(1, today.AddDays(-42));
        acmeSenior.AddInterview(2, today.AddDays(-30));
        acmeSenior.AddInterview(3, today.AddDays(-18));
        Hire(acmeSenior, today.AddDays(-3));
        apps.Add(acmeSenior);

        var globexLead = Make(today, "Globex", "Engineering Lead", WorkModel.Hybrid, "Porto", "Referral",
            "TypeScript, Node.js, System design", "4500 - 5600", "5200", "Offer accepted, starts next month.",
            appliedDaysAgo: 52, followUpDays: -25, contractMonths: 24);
        globexLead.UpdateStatus(ApplicationStatus.Interview, "Final round scheduled", today.AddDays(-35));
        globexLead.AddInterview(1, today.AddDays(-32));
        globexLead.AddInterview(2, today.AddDays(-14));
        Hire(globexLead, today.AddDays(-9));
        apps.Add(globexLead);

        return apps;
    }

    private static JobApplication Make(
        DateTimeOffset today,
        string company,
        string role,
        WorkModel workModel,
        string location,
        string source,
        string techStack,
        string salaryRange,
        string askedSalaryRange,
        string notes,
        int appliedDaysAgo,
        int followUpDays,
        int contractMonths,
        bool considering = false)
    {
        var companySlug = Slugify(company);
        var roleSlug = Slugify(role);
        return new JobApplication(
            company,
            role,
            workModel,
            location: location,
            source: source,
            techStack: techStack,
            salaryRange: salaryRange,
            askedSalaryRange: askedSalaryRange,
            notes: notes,
            appliedAt: today.AddDays(-appliedDaysAgo),
            postLink: $"https://example.com/jobs/{companySlug}-{roleSlug}",
            companyWebsite: $"https://example.com/{companySlug}",
            contractMonths: contractMonths,
            followUpAt: today.AddDays(followUpDays),
            status: considering ? ApplicationStatus.Considering : ApplicationStatus.Applied,
            savedAt: considering ? today.AddDays(-appliedDaysAgo) : null);
    }

    private static void Hire(JobApplication app, DateTimeOffset hiredAt)
    {
        app.Update(
            app.CompanyName,
            app.RoleTitle,
            app.WorkModel,
            app.Location,
            app.Source,
            app.PostLink,
            app.CompanyWebsite,
            app.TechStack,
            app.SalaryRange,
            app.AskedSalaryRange,
            app.Notes,
            app.AppliedAt,
            InterviewDates(app),
            contractMonths: app.ContractMonths,
            hiredAt: hiredAt,
            followUpAt: app.FollowUpAt);
    }

    private static List<DateTimeOffset?> InterviewDates(JobApplication app)
    {
        var maxRound = app.Interviews.Count == 0 ? 0 : app.Interviews.Max(i => i.Round);
        var dates = new List<DateTimeOffset?>(maxRound);
        for (var round = 1; round <= maxRound; round++)
        {
            dates.Add(app.Interviews
                .Where(i => i.Round == round)
                .Select(i => (DateTimeOffset?)i.Date)
                .FirstOrDefault());
        }

        return dates;
    }

    private static string Slugify(string value)
    {
        var builder = new StringBuilder(value.Length);
        var lastWasDash = true;
        foreach (var c in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
                lastWasDash = false;
            }
            else if (!lastWasDash)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        return builder.ToString().Trim('-');
    }
}
