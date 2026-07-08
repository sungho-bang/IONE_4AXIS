using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.ComponentModel;
using FAFramework.Utility;
using FALibrary;
using FALibrary.Part.MemoryBasePart;
using System.Threading;

namespace FAFramework
{
    /// <summary>
    /// MainWindow.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class MainWindow : Window
    {
        Mutex _mutex = null;
        public MainWindow()
        {
            string mutexName = System.Diagnostics.Process.GetCurrentProcess().ProcessName; //"FAFramework"
            bool isCreatedNew = false;
            _mutex = new Mutex(true, mutexName, out isCreatedNew);
            if (isCreatedNew == false)
            {
                MessageBox.Show("프로그램이 이미 실행중입니다.");
                Application.Current.Shutdown();
                return;
            }
            InitializeComponent();


#if DEBUG // 시뮬레이션 선택 화면
            if (MessageBox.Show("시뮬레이션 모드로 사용하시겠습니까?", "", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                Equipment.MainEquipment.SIMULATION_MODE = true;
            else
                Equipment.MainEquipment.SIMULATION_MODE = false;
#endif


            // initialize 화면 뿌리기
            LoadingWindow LoadingWindow = new FAFramework.LoadingWindow();
            LoadingWindow.Show();




            SetCheckNotExistDeviceInDeviceList();
            UtilityClass.BlockAltF4(this);

            Equipment.MainEquipment.Instance.Initialize();
            Equipment.MainEquipment.Instance.Start();

            var eqp = Equipment.MainEquipment.Instance.EquipmentManagerInstance.VT3500;
            if (Equipment.MainEquipment.SIMULATION_MODE)
            {
                try
                {
                    eqp.CommonUnit.EmergencyOff.InputIO[0].Value = true;
                }
                catch
                {

                }
            }

            var win = new VT3500.GUI.EquipmentWindow();
            eqp.Window = win;
            if (GetResolution(out bool windowMode, out int width, out int height))
            {
                if (windowMode)
                {
                    //win.WindowStyle = WindowStyle.SingleBorderWindow;
                    //win.WindowState = WindowState.Maximized;
                    win.Width = width;
                    win.Height = height;
                }
            }

            LoadingWindow.Close();

            win.Show(); // 설비 화면 보여주기 
        }

        private bool GetResolution(out bool windowMode, out int width, out int height)
        {
            var file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "resoulution.txt");
            
            windowMode = false;
            width = 1280;
            height = 1024;
            if (!System.IO.File.Exists(file)) return false;

            try
            {
                var text = System.IO.File.ReadAllText(file);
                var arr = text.Split(new char[] { ',' });
                if (arr[0].Trim().ToLower() == "window")
                    windowMode = true;
                width = int.Parse(arr[1]);
                height = int.Parse(arr[2]);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void SetCheckNotExistDeviceInDeviceList()
        {
            var file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CheckNotExistDeviceInDeviceList");
            ConfigClasses.GlobalConst.CHECK_EXIST_DEVICE_IN_DEVICELIST = !System.IO.File.Exists(file);
        }
    }
}