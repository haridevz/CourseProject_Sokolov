using System;
using CourseProject_Sokolov.Models;

namespace CourseProject_Sokolov.Services
{
    internal static class Session
    {
        public static UserAccount User { get; private set; }

        public static void SignIn(UserAccount user)
        {
            if (user == null) throw new ArgumentNullException("user");
            User = user;
        }

        public static void SignOut()
        {
            User = null;
        }

        public static bool IsSignedIn
        {
            get { return User != null; }
        }

        public static bool IsSeller
        {
            get { return User != null && User.RoleId == RoleId.Seller; }
        }

        public static bool IsMerchandiser
        {
            get { return User != null && User.RoleId == RoleId.Merchandiser; }
        }

        public static bool IsAdministrator
        {
            get { return User != null && User.RoleId == RoleId.Administrator; }
        }

        public static string Caption
        {
            get { return User == null ? string.Empty : User.Caption; }
        }

        public static bool CanSeeRevenue
        {
            get { return IsMerchandiser; }
        }

        public static bool CanCompleteOrder
        {
            get { return IsSeller; }
        }

        public static bool CanCancelOrder
        {
            get { return IsMerchandiser; }
        }

        public static bool CanEditProducts
        {
            get { return IsMerchandiser; }
        }
    }
}
