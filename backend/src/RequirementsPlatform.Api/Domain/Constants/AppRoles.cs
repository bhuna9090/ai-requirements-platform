namespace RequirementsPlatform.Api.Domain.Constants;

/// <summary>
/// Application roles for role-based authorization (Module 1).
/// </summary>
public static class AppRoles
{
    public const string Administrator = "Administrator";
    public const string BusinessAnalyst = "Business Analyst";
    public const string SolutionArchitect = "Solution Architect";
    public const string TechnicalLead = "Technical Lead";
    public const string QaEngineer = "QA Engineer";
    public const string ProjectManager = "Project Manager";

    public static readonly string[] All =
    {
        Administrator,
        BusinessAnalyst,
        SolutionArchitect,
        TechnicalLead,
        QaEngineer,
        ProjectManager
    };

    /// <summary>
    /// Roles allowed to create, update and archive projects (Module 2).
    /// </summary>
    public const string ProjectManagers = $"{Administrator},{ProjectManager},{BusinessAnalyst}";
}
