using System;
using System.Windows.Forms;
using CourseProject_Sokolov.Models;
using CourseProject_Sokolov.Services;

namespace CourseProject_Sokolov.Forms
{
    internal static class MainMenuFactory
    {
        public static Form ForCurrentUser()
        {
            if (!Session.IsSignedIn)
                return null;

            switch (Session.User.RoleId)
            {
                case RoleId.Seller:
                    return new FormMainSeller();
                case RoleId.Merchandiser:
                    return new FormMainMerchandiser();
                case RoleId.Administrator:
                    return new FormMainAdmin();
                default:
                    return null;
            }
        }
    }
}
