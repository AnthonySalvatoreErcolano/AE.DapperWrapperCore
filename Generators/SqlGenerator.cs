using Dapper;
using DapperWrapperAttributes.Attributes;
using System.Reflection;

namespace DapperWrapper.Builders
{
    /// <summary>
    /// Provides static methods for generating parameterized SQL statements for insert, update, and delete operations
    /// based on model types annotated with table and column attributes. The annotations come from the AE.DapperAttributes library.
    /// </summary>
    /// <remarks>The SqlGenerator class is intended for use with model types that are decorated with custom
    /// TableAttribute and ColumnAttribute metadata. It generates SQL statements and associated parameters suitable for
    /// use with Dapper or similar data access libraries. All methods require that the model type defines at least one
    /// primary key column via the ColumnAttribute. The generated SQL uses parameter placeholders to help prevent SQL
    /// injection and to support parameterized execution.</remarks>
    public static class SqlGenerator
    {

        /// <summary>
        /// Generates a parameterized SQL INSERT statement and associated parameters for the specified model type.
        /// </summary>
        /// <remarks>Properties marked as primary keys with KeyGeneration.AutoIncrement are excluded from
        /// the INSERT statement. For properties with KeyGeneration.GenerateGuid, a new GUID is generated and assigned
        /// if the value is null or empty. The method requires that properties to be included in the INSERT statement
        /// are decorated with ColumnAttribute.</remarks>
        /// <typeparam name="T">The type of the model to generate the INSERT statement for. Must be decorated with a TableAttribute and
        /// ColumnAttribute on relevant properties.</typeparam>
        /// <param name="model">The model instance containing the values to insert. Property values are used to populate the SQL parameters.</param>
        /// <returns>A tuple containing the generated SQL INSERT statement and a DynamicParameters object with the corresponding
        /// parameter values.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the model type is missing the TableAttribute or if no columns are found to insert.</exception>
        public static (string Sql, DynamicParameters Parameters) GenerateInsert<T>(T model)
        {
            var type = typeof(T);
            var tableAttr = type.GetCustomAttribute<TableAttribute>();
            if (tableAttr == null) throw new InvalidOperationException($"{type.Name} is missing TableAttribute");

            var tableName = tableAttr.Name;
            var columns = new List<string>();
            var values = new List<string>();
            var parameters = new DynamicParameters();

            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var prop in properties)
            {
                var columnAttr = prop.GetCustomAttribute<ColumnAttribute>();
                if (columnAttr == null) continue;

                if (columnAttr.IsPrimaryKey)
                {
                    switch (columnAttr.KeyGeneration)
                    {
                        case KeyGeneration.AutoIncrement:
                            continue;

                        case KeyGeneration.GenerateGuid:
                            var val = prop.GetValue(model);
                            if (val == null || (val is Guid g && g == Guid.Empty))
                            {
                                var newGuid = Guid.NewGuid();
                                prop.SetValue(model, newGuid);
                                parameters.Add(prop.Name, newGuid);
                            }
                            else
                            {
                                parameters.Add(prop.Name, val);
                            }
                            break;

                        case KeyGeneration.External:
                            parameters.Add(prop.Name, prop.GetValue(model));
                            break;
                    }
                }
                else
                {
                    parameters.Add(prop.Name, prop.GetValue(model));
                }

                columns.Add(columnAttr.Name ?? prop.Name);
                values.Add("@" + prop.Name);
            }

            if (!columns.Any()) throw new InvalidOperationException("No columns found to insert");

            var sql = $"INSERT INTO dbo.{tableName} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)})";
            return (sql, parameters);
        }
       
        /// <summary>
        /// Generates a parameterized SQL UPDATE statement and associated parameters for the specified model type.
        /// </summary>
        /// <remarks>The method uses reflection to inspect the model's properties and their associated
        /// ColumnAttribute metadata. Only properties with a ColumnAttribute are included in the generated SQL.
        /// Properties marked as primary keys are used to build the WHERE clause, ensuring that the update targets the
        /// correct row(s).</remarks>
        /// <typeparam name="T">The type of the model representing a database table row. Must be decorated with a TableAttribute and
        /// ColumnAttribute(s).</typeparam>
        /// <param name="model">The instance of the model containing the values to update. Properties marked as primary keys are used in the
        /// WHERE clause; other properties are included in the SET clause.</param>
        /// <returns>A tuple containing the generated SQL UPDATE statement and a DynamicParameters object with the corresponding
        /// parameter values.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the model type is missing the TableAttribute, if no columns are found to update, or if no primary
        /// key is defined for the update.</exception>
        public static (string Sql, DynamicParameters Parameters) GenerateUpdate<T>(T model)
        {
            var type = typeof(T);
            var tableAttr = type.GetCustomAttribute<TableAttribute>();
            if (tableAttr == null) throw new InvalidOperationException($"{type.Name} is missing TableAttribute");

            var tableName = tableAttr.Name;
            var setClauses = new List<string>();
            var whereClauses = new List<string>();
            var parameters = new DynamicParameters();

            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var prop in properties)
            {
                var columnAttr = prop.GetCustomAttribute<ColumnAttribute>();
                if (columnAttr == null) continue;

                var colName = columnAttr.Name ?? prop.Name;
                var val = prop.GetValue(model);

                if (columnAttr.IsPrimaryKey)
                {
                    whereClauses.Add($"{colName} = @{prop.Name}");
                    parameters.Add(prop.Name, val);
                }
                else
                {
                    setClauses.Add($"{colName} = @{prop.Name}");
                    parameters.Add(prop.Name, val);
                }
            }

            if (!setClauses.Any()) throw new InvalidOperationException("No columns found to update");
            if (!whereClauses.Any()) throw new InvalidOperationException("No primary key defined for update");

            var sql = $"UPDATE {tableName} SET {string.Join(", ", setClauses)} WHERE {string.Join(" AND ", whereClauses)}";
            return (sql, parameters);
        }

        /// <summary>
        /// Generates a parameterized SQL DELETE statement and associated parameters for the specified model type based
        /// on its primary key properties.
        /// </summary>
        /// <remarks>The generated SQL statement targets the table specified by the TableAttribute on the
        /// model type and includes a WHERE clause for each property marked as a primary key. Only primary key
        /// properties are used to construct the WHERE clause.</remarks>
        /// <typeparam name="T">The type of the model representing the database table. Must be decorated with a TableAttribute and have at
        /// least one property marked as a primary key using ColumnAttribute.</typeparam>
        /// <param name="model">The instance of the model containing the primary key values to use in the DELETE statement. Cannot be null.</param>
        /// <returns>A tuple containing the generated SQL DELETE statement and a DynamicParameters object with the primary key
        /// values.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the model type is not decorated with TableAttribute or if no primary key is defined on the model.</exception>
        public static (string Sql, DynamicParameters Parameters) GenerateDelete<T>(T model)
        {
            var type = typeof(T);
            var tableAttr = type.GetCustomAttribute<TableAttribute>();
            if (tableAttr == null) throw new InvalidOperationException($"{type.Name} is missing TableAttribute");

            var tableName = tableAttr.Name;
            var whereClauses = new List<string>();
            var parameters = new DynamicParameters();

            var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var prop in properties)
            {
                var columnAttr = prop.GetCustomAttribute<ColumnAttribute>();
                if (columnAttr == null) continue;
                if (!columnAttr.IsPrimaryKey) continue;

                var colName = columnAttr.Name ?? prop.Name;
                whereClauses.Add($"{colName} = @{prop.Name}");
                parameters.Add(prop.Name, prop.GetValue(model));
            }

            if (!whereClauses.Any()) throw new InvalidOperationException("No primary key defined for delete");

            var sql = $"DELETE FROM {tableName} WHERE {string.Join(" AND ", whereClauses)}";
            return (sql, parameters);
        }
    }
}

