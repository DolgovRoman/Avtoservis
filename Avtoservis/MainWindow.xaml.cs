using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Avtoservis
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password.Trim();

            if (login == "" || password == "")
            {
                lblError.Text = "Введите логин и пароль.";
                return;
            }

            try
            {
                var user = App.Context.AVTO_Sotrudnik
                    .FirstOrDefault(s => s.Login == login && s.Parol == password);

                if (user == null)
                {
                    lblError.Text = "Неверный логин или пароль.";
                    return;
                }

                var dolzhnost = App.Context.AVTO_Dolznost
                    .FirstOrDefault(d => d.ID_dolznost == user.Dolzhnost);

                if (dolzhnost == null)
                {
                    lblError.Text = "Не найдена должность.";
                    return;
                }

                MessageBox.Show($"Добро пожаловать, {user.Imya} {user.Familiya}!\nВаша должность: {dolzhnost.Naimenovanie}",
                                "Успешный вход",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);

                Window nextWindow = null;

                switch (dolzhnost.ID_dolznost)
                {
                    case 1: nextWindow = new Buhgalter(); break;
                    case 2: nextWindow = new AdminWindow(); break;
                    case 3: nextWindow = new MechanicWindow(user); break;
                    default:
                        MessageBox.Show("Неизвестная роль.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                }

                nextWindow.Show();
                this.Close();
            }
            catch
            {
                lblError.Text = "Ошибка подключения к базе данных.";
            }
        }
    }
}