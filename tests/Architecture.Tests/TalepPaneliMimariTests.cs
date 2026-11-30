namespace CarGallery.Architecture.Tests;

/// <summary>`0032` — talep paneli kartının sınır ölçüleri: `Notifications` yaprak kalır (C2) ve şema değişmez (C9).</summary>
public sealed class TalepPaneliMimariTests
{
    [Fact(DisplayName = "0032/AC-38: hiçbir modül projesi Notifications ya da Notifications.Contracts'a referans vermez (Leads dâhil)")]
    public void Notifications_YaprakKalir()
    {
        string[] gelen =
        [
            .. SolutionLayout.ProjectFiles()
                .Where(project => SolutionLayout.IsModuleProject(project) && SolutionLayout.ModuleNameOf(project) != "Notifications")
                .Where(project => SolutionLayout.ProjectReferences(project).Any(reference => SolutionLayout.ModuleNameOf(reference) == "Notifications"))
                .Select(SolutionLayout.ModuleNameOf),
        ];

        Assert.Empty(gelen);

        // Pozitif kontrol: aynı tarama gelen bir referansı görüyor (Notifications → Leads.Contracts).
        Assert.Contains(
            SolutionLayout.ProjectFiles(),
            project => SolutionLayout.IsModuleProject(project)
                && SolutionLayout.ModuleNameOf(project) == "Notifications"
                && SolutionLayout.ProjectReferences(project).Any(reference => SolutionLayout.ModuleNameOf(reference) == "Leads"));
    }

    [Fact(DisplayName = "0032/AC-93: leads ve notifications şemalarında yeni migration yok")]
    public void Migration_Yok()
    {
        Assert.Equal(
            ["20260922080303_InitialLeads", "20260922080321_AddLeadDeleteGuard", "20261119115756_LeadPrivacyNotice"],
            Migrations("Leads", "Leads"));
        Assert.Equal(
            ["20261004171733_InitialNotifications", "20261004171816_SeedNotificationTemplates", "20261119120312_NewsletterSubscriptions", "20261119120332_SeedNewsletterTemplates"],
            Migrations("Notifications", "Notifications"));
    }

    private static string[] Migrations(string modul, string proje) =>
    [
        .. Directory.GetFiles(Path.Combine(SolutionLayout.Root, "src", "Modules", modul, proje, "Infrastructure", "Migrations"), "*.cs")
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .Where(ad => !ad.EndsWith(".Designer", StringComparison.Ordinal) && !ad.EndsWith("ModelSnapshot", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal),
    ];
}
