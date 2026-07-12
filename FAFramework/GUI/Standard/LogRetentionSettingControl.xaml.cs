using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FAFramework.GUI.Standard
{
    /// <summary>
    /// LogRetentionSettingControl.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class LogRetentionSettingControl : UserControl, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged = delegate { };

        public static readonly DependencyProperty ReadOnlyProperty =
            DependencyProperty.Register("ReadOnly", typeof(bool), typeof(LogRetentionSettingControl));

        public bool ReadOnly
        {
            get { return (bool)GetValue(ReadOnlyProperty); }
            set { SetValue(ReadOnlyProperty, value); }
        }

        private ObservableCollection<LogRetentionSettingItem> _retentionItems;
        public ObservableCollection<LogRetentionSettingItem> RetentionItems
        {
            get { return _retentionItems; }
            set
            {
                _retentionItems = value;
                NotifyPropertyChanged("RetentionItems");
            }
        }

        public LogRetentionSettingControl()
        {
            RetentionItems = new ObservableCollection<LogRetentionSettingItem>(CreateItems());
            InitializeComponent();
            LoadSettings();
        }

        public bool SaveSettings()
        {
            try
            {
                if (ValidateTextBoxes() == false)
                    return false;

                var map = RetentionItems.ToDictionary(
                    item => item.Key,
                    item => item.Days,
                    StringComparer.OrdinalIgnoreCase);

                Manager.LogRetentionSettings.SaveDays(map);
                return true;
            }
            catch (Exception e)
            {
                MessageBox.Show("로그 보관일 저장 중 오류가 발생했습니다.\r\n" + e.Message, "Log");
                Manager.LogManager.Instance.WriteSystemLog(e.ToString());
                return false;
            }
        }

        private void LoadSettings()
        {
            try
            {
                var days = Manager.LogRetentionSettings.GetAllDays();

                foreach (var item in RetentionItems)
                {
                    int value;
                    if (days.TryGetValue(item.Key, out value))
                        item.Days = value;
                }
            }
            catch (Exception e)
            {
                Manager.LogManager.Instance.WriteSystemLog(e.ToString());
            }
        }

        private bool ValidateTextBoxes()
        {
            foreach (var textBox in FindVisualChildren<TextBox>(this))
            {
                if ((textBox.Tag as string) != "Days")
                    continue;

                int days;
                if (int.TryParse(textBox.Text, out days) == false || days <= 0)
                {
                    MessageBox.Show("로그 보관일은 1일 이상 숫자로 입력해야 합니다.", "Log");
                    textBox.Focus();
                    textBox.SelectAll();
                    return false;
                }

                var item = textBox.DataContext as LogRetentionSettingItem;
                if (item != null)
                    item.Days = days;
            }

            foreach (var item in RetentionItems)
            {
                if (item.Days <= 0)
                {
                    MessageBox.Show(item.DisplayName + " 로그 보관일은 1일 이상 숫자로 입력해야 합니다.", "Log");
                    return false;
                }
            }

            return true;
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject dependencyObject)
            where T : DependencyObject
        {
            if (dependencyObject == null)
                yield break;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(dependencyObject); i++)
            {
                var child = VisualTreeHelper.GetChild(dependencyObject, i);

                var result = child as T;
                if (result != null)
                    yield return result;

                foreach (var item in FindVisualChildren<T>(child))
                    yield return item;
            }
        }

        private static IEnumerable<LogRetentionSettingItem> CreateItems()
        {
            yield return new LogRetentionSettingItem("전체 기본값", "DefaultDays", "설정 키 누락 시 적용");
            yield return new LogRetentionSettingItem("SystemLog", "SystemLogDays", @"Log\SystemLog, SystemLog.log");
            yield return new LogRetentionSettingItem("TraceLog", "TraceLogDays", @"Log\[설비]\TraceLog");
            yield return new LogRetentionSettingItem("IMarkLog", "IMarkLogDays", @"Log\[설비]\IMarkLog");
            yield return new LogRetentionSettingItem("AlarmLog", "AlarmLogDays", @"Log\[설비]\AlarmLog");
            yield return new LogRetentionSettingItem("ECLog", "ECLogDays", @"Log\[설비]\ECLog");
            yield return new LogRetentionSettingItem("ECParsingLog", "ECParsingLogDays", @"Log\[설비]\ECLog\ParsingDataLog");
            yield return new LogRetentionSettingItem("ProductLog", "ProductLogDays", @"Log\[설비]\Product");
            yield return new LogRetentionSettingItem("SimaxLog", "SimaxLogDays", @"Log\[설비]\SimaxLog");
            yield return new LogRetentionSettingItem("StateLog", "StateLogDays", @"Log\[설비]\StateLog");
            yield return new LogRetentionSettingItem("DebugLog", "DebugLogDays", @"Log\[설비]\DebugLog");
            yield return new LogRetentionSettingItem("MTBILog", "MTBILogDays", @"Log\[설비]\MTBI");
            yield return new LogRetentionSettingItem("TPLog", "TPLogDays", @"Log\TPLog");
            yield return new LogRetentionSettingItem("PackingLog", "PackingLogDays", @"c:\EQP_LOG");
            yield return new LogRetentionSettingItem("설정 백업", "ConfigBackupDays", @"c:\backup\config");
        }

        private void DaysTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = e.Text.Any(item => char.IsDigit(item) == false);
        }

        private void DaysTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)) == false)
            {
                e.CancelCommand();
                return;
            }

            var text = e.DataObject.GetData(typeof(string)) as string;
            if (string.IsNullOrEmpty(text) || text.Any(item => char.IsDigit(item) == false))
                e.CancelCommand();
        }

        private void NotifyPropertyChanged(string propertyName = "")
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class LogRetentionSettingItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged = delegate { };

        private int _days;

        public string DisplayName { get; private set; }
        public string Key { get; private set; }
        public string Description { get; private set; }

        public int Days
        {
            get { return _days; }
            set
            {
                if (_days == value) return;
                _days = value;
                NotifyPropertyChanged("Days");
            }
        }

        public LogRetentionSettingItem(string displayName, string key, string description)
        {
            DisplayName = displayName;
            Key = key;
            Description = description;
            Days = Manager.LogRetentionSettings.DEFAULT_RETENTION_DAYS;
        }

        private void NotifyPropertyChanged(string propertyName = "")
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
