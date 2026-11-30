using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace TerraNova.Api.Services
{
    // Prepara la base de datos al iniciar la API. Ejecuta BaseDatos/ScriptCompleto.sql
    // (tablas + datos de prueba + usuario admin) solo cuando faltan las tablas:
    //   - Base ya creada y vacia (hosting: el panel la crea y el usuario no tiene permisos sobre master):
    //     crea las tablas dentro de esa base, en una transaccion.
    //   - Base inexistente (primera ejecucion en una PC nueva): la crea desde master.
    // Si las tablas ya existen, solo aplica Actualizaciones.sql: nunca borra datos existentes.
    public static class InicializadorBaseDatos
    {
        private const int NoSePuedeAbrirLaBase = 4060;

        // Devuelve true si las tablas se crearon en esta ejecucion (hay que cargar los datos de demostracion)
        public static bool Ejecutar(string? CadenaConexion, ILogger Log)
        {
            if (string.IsNullOrWhiteSpace(CadenaConexion))
                throw new InvalidOperationException("Falta la cadena de conexión 'CadenaSql' (ver appsettings.Local.example.json).");

            var Datos = new SqlConnectionStringBuilder(CadenaConexion);
            var NombreBd = string.IsNullOrWhiteSpace(Datos.InitialCatalog) ? "TerraNovaDB" : Datos.InitialCatalog;
            Datos.InitialCatalog = NombreBd;

            using (var Conexion = AbrirSiExiste(Datos.ConnectionString))
            {
                if (Conexion is not null)
                {
                    if (TieneTablas(Conexion))
                    {
                        Log.LogInformation("Base de datos '{Bd}' encontrada en {Servidor}.", NombreBd, Datos.DataSource);
                        Actualizar(Conexion, Log, NombreBd);
                        return false;
                    }

                    Log.LogWarning("La base '{Bd}' existe pero está vacía. Creando las tablas...", NombreBd);
                    EjecutarEnTransaccion(Conexion, SinCrearBase(LeerScript(NombreBd)));
                    Actualizar(Conexion, Log, NombreBd);
                    Log.LogWarning("Tablas de '{Bd}' creadas con datos de prueba. Usuario: admin / Admin123!", NombreBd);
                    return true;
                }
            }

            CrearDesdeMaster(Datos, NombreBd, Log);
            return true;
        }

        // null si la base no existe (error 4060); cualquier otro error (servidor caido, clave mal) se propaga
        private static SqlConnection? AbrirSiExiste(string Cadena)
        {
            var Conexion = new SqlConnection(Cadena);
            try
            {
                Conexion.Open();
                return Conexion;
            }
            catch (SqlException ex) when (ex.Errors.Cast<SqlError>().Any(E => E.Number == NoSePuedeAbrirLaBase))
            {
                Conexion.Dispose();
                return null;
            }
        }

        private static bool TieneTablas(SqlConnection Conexion)
        {
            using var Comando = new SqlCommand("SELECT OBJECT_ID(N'dbo.Trabajadores', N'U')", Conexion);
            return Comando.ExecuteScalar() is not DBNull and not null;
        }

        private static void CrearDesdeMaster(SqlConnectionStringBuilder Datos, string NombreBd, ILogger Log)
        {
            Datos.InitialCatalog = "master";
            using var Conexion = new SqlConnection(Datos.ConnectionString);
            Conexion.Open();

            // El error 4060 tambien aparece si la base EXISTE pero este usuario no puede abrirla
            // (sin permisos, fuera de linea): en ese caso no se crea ni se borra nada.
            using (var Existe = new SqlCommand("SELECT DB_ID(@Nombre)", Conexion))
            {
                Existe.Parameters.AddWithValue("@Nombre", NombreBd);
                if (Existe.ExecuteScalar() is not DBNull and not null)
                    throw new InvalidOperationException(
                        $"La base '{NombreBd}' existe pero este usuario no puede abrirla. Revise los permisos del usuario de la cadena 'CadenaSql'.");
            }

            Log.LogWarning("La base '{Bd}' no existe en {Servidor}. Creándola con ScriptCompleto.sql...", NombreBd, Datos.DataSource);

            try
            {
                foreach (var Lote in DividirLotes(LeerScript(NombreBd)))
                {
                    using var Comando = new SqlCommand(Lote, Conexion) { CommandTimeout = 120 };
                    Comando.ExecuteNonQuery();
                }
            }
            catch
            {
                // Si fallo a medias, se borra la base que ACABAMOS de crear (no existia antes),
                // para no dejarla incompleta: en el proximo inicio se vuelve a intentar desde cero.
                using var Limpiar = new SqlCommand(
                    $"USE master; IF DB_ID(@Nombre) IS NOT NULL BEGIN " +
                    $"ALTER DATABASE [{NombreBd.Replace("]", "]]")}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                    $"DROP DATABASE [{NombreBd.Replace("]", "]]")}]; END", Conexion);
                Limpiar.Parameters.AddWithValue("@Nombre", NombreBd);
                Limpiar.ExecuteNonQuery();
                throw;
            }

            Conexion.ChangeDatabase(NombreBd);
            Actualizar(Conexion, Log, NombreBd);
            Log.LogWarning("Base de datos '{Bd}' creada con datos de prueba. Usuario: admin / Admin123!", NombreBd);
        }

        // El script usa el nombre TerraNovaDB; si se eligio otro nombre, se reemplaza
        private static string LeerScript(string NombreBd) =>
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "BaseDatos", "ScriptCompleto.sql"))
                .Replace("TerraNovaDB", NombreBd);

        // Quita el CREATE DATABASE y el USE: las tablas se crean en la base de la conexion
        private static string SinCrearBase(string Script)
        {
            var SinCreate = Regex.Replace(Script,
                @"IF\s+NOT\s+EXISTS\s*\(\s*SELECT\s+name\s+FROM\s+sys\.databases[\s\S]*?\bEND\b", "",
                RegexOptions.IgnoreCase);
            return Regex.Replace(SinCreate, @"^\s*USE\s+\[?[\w.\-]+\]?\s*;?\s*$", "",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);
        }

        // Todo o nada: si un lote falla, la base queda vacia como estaba y el proximo inicio lo reintenta
        private static void EjecutarEnTransaccion(SqlConnection Conexion, string Script)
        {
            using var Transaccion = Conexion.BeginTransaction();
            foreach (var Lote in DividirLotes(Script))
            {
                using var Comando = new SqlCommand(Lote, Conexion, Transaccion) { CommandTimeout = 120 };
                Comando.ExecuteNonQuery();
            }
            Transaccion.Commit();
        }

        // Aplica BaseDatos/Actualizaciones.sql (idempotente) para que las bases ya creadas
        // reciban las columnas y tablas nuevas sin perder datos. La conexion ya apunta a la base.
        private static void Actualizar(SqlConnection Conexion, ILogger Log, string NombreBd)
        {
            var Ruta = Path.Combine(AppContext.BaseDirectory, "BaseDatos", "Actualizaciones.sql");
            if (!File.Exists(Ruta)) return;

            foreach (var Lote in DividirLotes(File.ReadAllText(Ruta)))
            {
                using var Comando = new SqlCommand(Lote, Conexion) { CommandTimeout = 120 };
                Comando.ExecuteNonQuery();
            }
            Log.LogInformation("Actualizaciones de la base '{Bd}' aplicadas.", NombreBd);
        }

        // SQL Server no entiende "GO": se separa el script en lotes
        private static IEnumerable<string> DividirLotes(string Script) =>
            Regex.Split(Script, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
                .Where(L => !string.IsNullOrWhiteSpace(L));
    }
}
