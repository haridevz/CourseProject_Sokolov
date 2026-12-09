using System;

namespace CourseProject_Sokolov.Models
{
    internal static class RoleId
    {
        public const int Seller = 1;
        public const int Merchandiser = 2;
        public const int Administrator = 3;
    }

    internal static class StatusId
    {
        public const int Accepted = 1;
        public const int Completed = 2;
        public const int Cancelled = 3;
    }

    internal sealed class UserAccount
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public string Login { get; set; }

        public string Caption
        {
            get { return RoleName + " — " + FullName; }
        }
    }
}
