using System.Windows;
using LibraryFund.Views;

namespace LibraryFund
{
    public partial class App : Application
    {
        // Информация о том, кто текущий пользователь в данный момент
        public static UserInfo CurrentUser { get; set; }
    }
}