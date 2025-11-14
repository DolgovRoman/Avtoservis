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
using System.Windows.Shapes;


namespace Avtoservis
{
    public partial class EditServiceWindow : Window
    {
        private AVTO_Usluga current;

        public EditServiceWindow(AVTO_Usluga u)
        {
            InitializeComponent();
            current = u ?? new AVTO_Usluga();
            if (u != null)
                FillFields();
        }

        private void FillFields()
        {
            tbNazvanie.Text = current.Nazvanie;
            tbCena.Text = current.Cena.ToString();
            tbSrok.Text = current.Srok_vipolneniya;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                current.Nazvanie = tbNazvanie.Text;
                decimal price;
                current.Cena = decimal.TryParse(tbCena.Text, out price) ? price : 0;
                current.Srok_vipolneniya = tbSrok.Text;

                if (current.ID_Usluga == 0)
                    App.Context.AVTO_Usluga.Add(current);

                App.Context.SaveChanges();
                MessageBox.Show("Услуга сохранена");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => Close();
    }
}
