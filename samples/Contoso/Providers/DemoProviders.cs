using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Security;

namespace Contoso.Providers
{
    // The kind of custom providers MVC 5 apps plug into <membership> and <roleManager>.
    public class DemoMembershipProvider : MembershipProvider
    {
        static readonly Dictionary<string, string> Users = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "carol", "curie" } };
        public override bool ValidateUser(string username, string password) => Users.TryGetValue(username ?? "", out var p) && p == password;
        public override MembershipUser GetUser(string username, bool userIsOnline) =>
            Users.ContainsKey(username) ? new MembershipUser(Name, username, username, username + "@example.org", null, null, true, false, DateTime.Today, DateTime.Today, DateTime.Today, DateTime.Today, DateTime.MinValue) : null;
        public override string ApplicationName { get; set; } = "/";
        public override bool EnablePasswordReset => false;
        public override bool EnablePasswordRetrieval => false;
        public override int MaxInvalidPasswordAttempts => 5;
        public override int MinRequiredNonAlphanumericCharacters => 0;
        public override int MinRequiredPasswordLength => 4;
        public override int PasswordAttemptWindow => 10;
        public override MembershipPasswordFormat PasswordFormat => MembershipPasswordFormat.Clear;
        public override string PasswordStrengthRegularExpression => "";
        public override bool RequiresQuestionAndAnswer => false;
        public override bool RequiresUniqueEmail => false;
        public override bool ChangePassword(string u, string o, string n) => throw new NotSupportedException();
        public override bool ChangePasswordQuestionAndAnswer(string u, string p, string q, string a) => throw new NotSupportedException();
        public override MembershipUser CreateUser(string u, string p, string e, string q, string a, bool i, object k, out MembershipCreateStatus s) => throw new NotSupportedException();
        public override bool DeleteUser(string u, bool d) => throw new NotSupportedException();
        public override MembershipUserCollection FindUsersByEmail(string e, int i, int s, out int t) => throw new NotSupportedException();
        public override MembershipUserCollection FindUsersByName(string n, int i, int s, out int t) => throw new NotSupportedException();
        public override MembershipUserCollection GetAllUsers(int i, int s, out int t) => throw new NotSupportedException();
        public override int GetNumberOfUsersOnline() => 0;
        public override string GetPassword(string u, string a) => throw new NotSupportedException();
        public override MembershipUser GetUser(object k, bool o) => GetUser((string)k, o);
        public override string GetUserNameByEmail(string e) => null;
        public override string ResetPassword(string u, string a) => throw new NotSupportedException();
        public override bool UnlockUser(string u) => false;
        public override void UpdateUser(MembershipUser user) { }
    }

    public class DemoRoleProvider : RoleProvider
    {
        public override string ApplicationName { get; set; } = "/";
        public override string[] GetRolesForUser(string username) => string.Equals(username, "carol", StringComparison.OrdinalIgnoreCase) ? new[] { "Editors" } : new string[0];
        public override bool IsUserInRole(string username, string roleName) => GetRolesForUser(username).Contains(roleName);
        public override string[] GetAllRoles() => new[] { "Editors" };
        public override bool RoleExists(string roleName) => roleName == "Editors";
        public override string[] GetUsersInRole(string roleName) => roleName == "Editors" ? new[] { "carol" } : new string[0];
        public override void AddUsersToRoles(string[] u, string[] r) => throw new NotSupportedException();
        public override void CreateRole(string r) => throw new NotSupportedException();
        public override bool DeleteRole(string r, bool t) => throw new NotSupportedException();
        public override string[] FindUsersInRole(string r, string u) => throw new NotSupportedException();
        public override void RemoveUsersFromRoles(string[] u, string[] r) => throw new NotSupportedException();
    }
}
