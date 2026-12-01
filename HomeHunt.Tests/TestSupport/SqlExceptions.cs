using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Data.SqlClient;

namespace HomeHunt.Tests.TestSupport
{
    public static class SqlExceptions
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static SqlException WithNumber(int number)
        {
            SqlError error = (SqlError)RuntimeHelpers.GetUninitializedObject(typeof(SqlError));
            FieldInfo numberField = typeof(SqlError).GetFields(Any).First(f => f.FieldType == typeof(int) && f.Name.Contains("number", StringComparison.OrdinalIgnoreCase));
            numberField.SetValue(error, number);

            SqlErrorCollection errors = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), nonPublic: true)!;
            typeof(SqlErrorCollection).GetMethod("Add", Any)!.Invoke(errors, new object[] { error });

            SqlException exception = (SqlException)RuntimeHelpers.GetUninitializedObject(typeof(SqlException));
            FieldInfo errorsField = typeof(SqlException).GetFields(Any).First(f => f.FieldType == typeof(SqlErrorCollection));
            errorsField.SetValue(exception, errors);

            return exception;
        }
    }
}
