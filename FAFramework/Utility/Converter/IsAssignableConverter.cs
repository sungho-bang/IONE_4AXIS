using System;
using System.Globalization;
using System.Reflection;
using System.Windows.Data;

namespace FAFramework.Utility.Converter
{
    public class IsAssignableConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                var obj = value;
                var parameterText = parameter as string;
                if (obj == null || string.IsNullOrEmpty(parameterText)) return false;

                var paramArr = parameterText.Split('/');
                var typeName = paramArr[0];
                var assembly = Assembly.GetExecutingAssembly();
                if (typeName.Split(':').Length > 1)
                {
                    var arr = typeName.Split(':');
                    assembly = FindLoadedAssembly(arr[0]);
                    if (assembly == null) return false;
                    typeName = arr[1];
                }

                var type = assembly.GetType(typeName as string);
                if (type == null) return false;

                var result = type.IsAssignableFrom(obj.GetType());
                if (result == false) return false;

                if (paramArr.Length > 1)
                {
                    var propertyInfo = paramArr[1].Split('=');
                    if (propertyInfo.Length == 2)
                    {
                        var propertyName = propertyInfo[0];
                        var property = obj.GetType().GetProperty(propertyName);
                        if (property == null) return false;

                        var propertyValue = System.Convert.ChangeType(propertyInfo[1], property.PropertyType, culture);
                        if (!ValueType.Equals(propertyValue,
                            property.GetValue(obj)))
                        {
                            result = false;
                        }
                    }
                }

                return result;
            }
            catch
            {
                return false;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new InvalidOperationException("IsAssignableConverter can only be used OneWay.");
        }

        private Assembly FindLoadedAssembly(string assemblyName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (string.Equals(assembly.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase))
                    return assembly;
            }

            return null;
        }
    }
}
