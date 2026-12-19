namespace OPAOWebService.Server.Data.Constants
{
    /// <summary>
    /// Built-in role names and authorization policy names for RBAC.
    /// </summary>
    public static class RolesAndPolicies
    {
        // Built-in roles
        public const string RootRole = "Root";
        public const string AssessorAdminRole = "AssessorAdmin";
        public const string AssessorRole = "Assessor";
        public const string ViewerRole = "Viewer";

        // Policy names
        public const string RootOnlyPolicy = "RootOnly";
        public const string AssessorAdminPolicy = "AssessorAdmin";
        public const string AssessorOrAbovePolicy = "AssessorOrAbove";
        public const string AuthenticatedUserPolicy = "AuthenticatedUser";

        public static readonly string[] BuiltInRoles =
        [
            RootRole,
            AssessorAdminRole,
            AssessorRole,
            ViewerRole
        ];
    }
}
