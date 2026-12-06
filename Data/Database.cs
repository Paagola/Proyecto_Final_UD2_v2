using System.IO;
using Microsoft.Data.Sqlite;
using SeriesApp.Models;

namespace SeriesApp.Data
{
    public class Database
    {
        private readonly string _connectionString;

        public Database()
        {
            string ruta = Path.Combine(AppContext.BaseDirectory, "series.db");
            _connectionString = $"Data Source={ruta}";
            CrearTablas();
        }

        private SqliteConnection Abrir()
        {
            var con = new SqliteConnection(_connectionString);
            con.Open();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "PRAGMA foreign_keys = ON;";
            cmd.ExecuteNonQuery();
            return con;
        }

        private void CrearTablas()
        {
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Plataformas (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nombre TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS Series (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nombre TEXT NOT NULL,
                    PlataformaId INTEGER NOT NULL,
                    Anio INTEGER,
                    Temporadas INTEGER,
                    Nota REAL,
                    Estado TEXT,
                    Sinopsis TEXT,
                    FOREIGN KEY (PlataformaId) REFERENCES Plataformas(Id)
                );";
            cmd.ExecuteNonQuery();

            // si la base de datos esta vacia meto unos datos de prueba
            cmd.CommandText = "SELECT COUNT(*) FROM Plataformas";
            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
            {
                InsertarPlataforma("Netflix");
                InsertarPlataforma("HBO Max");
                InsertarPlataforma("Disney+");
                InsertarPlataforma("Prime Video");

                InsertarSerie(new Serie { Nombre = "Stranger Things", PlataformaId = 1, Anio = 2016, Temporadas = 5, Nota = 8.7, Estado = "Vista", Sinopsis = "Un grupo de amigos se enfrenta a fuerzas sobrenaturales en Hawkins." });
                InsertarSerie(new Serie { Nombre = "Dark", PlataformaId = 1, Anio = 2017, Temporadas = 3, Nota = 9.0, Estado = "Vista", Sinopsis = "Viajes en el tiempo y secretos familiares en un pueblo alemán." });
                InsertarSerie(new Serie { Nombre = "The Last of Us", PlataformaId = 2, Anio = 2023, Temporadas = 2, Nota = 8.8, Estado = "Viendo", Sinopsis = "Un superviviente escolta a una joven por un EE. UU. postapocalíptico." });
                InsertarSerie(new Serie { Nombre = "Succession", PlataformaId = 2, Anio = 2018, Temporadas = 4, Nota = 8.9, Estado = "Pendiente", Sinopsis = "Los herederos de un imperio mediático luchan por el control." });
                InsertarSerie(new Serie { Nombre = "The Mandalorian", PlataformaId = 3, Anio = 2019, Temporadas = 3, Nota = 8.5, Estado = "Viendo", Sinopsis = "Un cazarrecompensas protege a un misterioso niño." });
                InsertarSerie(new Serie { Nombre = "The Boys", PlataformaId = 4, Anio = 2019, Temporadas = 4, Nota = 8.7, Estado = "Pendiente", Sinopsis = "Unos vigilantes se enfrentan a superhéroes corruptos." });
            }
        }

        // ----- Plataformas -----

        public List<Plataforma> ListarPlataformas()
        {
            var lista = new List<Plataforma>();
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT Id, Nombre FROM Plataformas ORDER BY Nombre";
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new Plataforma { Id = r.GetInt32(0), Nombre = r.GetString(1) });
            return lista;
        }

        public void InsertarPlataforma(string nombre)
        {
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "INSERT INTO Plataformas (Nombre) VALUES (@nombre)";
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.ExecuteNonQuery();
        }

        public void ActualizarPlataforma(int id, string nombre)
        {
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "UPDATE Plataformas SET Nombre=@nombre WHERE Id=@Id";
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }

        public int ContarSeriesDePlataforma(int id)
        {
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Series WHERE PlataformaId=@Id";
            cmd.Parameters.AddWithValue("@Id", id);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void EliminarPlataforma(int id)
        {
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM Plataformas WHERE Id=@Id";
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }

        // ----- Series -----

        // Si plataformaId es null salen las series de todas las plataformas.
        // Si texto o estado van vacios, ese filtro no se aplica.
        public List<Serie> ListarSeries(int? plataformaId, string texto, string estado)
        {
            var lista = new List<Serie>();
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = @"
                SELECT s.Id, s.Nombre, s.PlataformaId, p.Nombre, s.Anio, s.Temporadas, s.Nota, s.Estado, s.Sinopsis
                FROM Series s
                JOIN Plataformas p ON p.Id = s.PlataformaId
                WHERE (@plataformaId IS NULL OR s.PlataformaId = @plataformaId)
                  AND (@texto = '' OR s.Nombre LIKE '%' || @texto || '%')
                  AND (@estado = '' OR s.Estado = @estado)
                ORDER BY s.Nombre";
            cmd.Parameters.AddWithValue("@plataformaId", plataformaId.HasValue ? plataformaId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@texto", texto ?? "");
            cmd.Parameters.AddWithValue("@estado", estado ?? "");
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                lista.Add(new Serie
                {
                    Id = r.GetInt32(0),
                    Nombre = r.GetString(1),
                    PlataformaId = r.GetInt32(2),
                    PlataformaNombre = r.GetString(3),
                    Anio = r.IsDBNull(4) ? 0 : r.GetInt32(4),
                    Temporadas = r.IsDBNull(5) ? 0 : r.GetInt32(5),
                    Nota = r.IsDBNull(6) ? 0 : r.GetDouble(6),
                    Estado = r.IsDBNull(7) ? "Pendiente" : r.GetString(7),
                    Sinopsis = r.IsDBNull(8) ? "" : r.GetString(8)
                });
            }
            return lista;
        }

        public void InsertarSerie(Serie s)
        {
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = @"INSERT INTO Series (Nombre, PlataformaId, Anio, Temporadas, Nota, Estado, Sinopsis)
                                VALUES (@nombre, @plataformaId, @anio, @temporadas, @nota, @estado, @sinopsis)";
            Rellenar(cmd, s);
            cmd.ExecuteNonQuery();
        }

        public void ActualizarSerie(Serie s)
        {
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = @"UPDATE Series SET Nombre=@nombre, PlataformaId=@plataformaId, Anio=@anio,
                                Temporadas=@temporadas, Nota=@nota, Estado=@estado, Sinopsis=@sinopsis
                                WHERE Id=@Id";
            Rellenar(cmd, s);
            cmd.Parameters.AddWithValue("@Id", s.Id);
            cmd.ExecuteNonQuery();
        }

        public void EliminarSerie(int id)
        {
            using var con = Abrir();
            using var cmd = con.CreateCommand();
            cmd.CommandText = "DELETE FROM Series WHERE Id=@Id";
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }

        private static void Rellenar(SqliteCommand cmd, Serie s)
        {
            cmd.Parameters.AddWithValue("@nombre", s.Nombre);
            cmd.Parameters.AddWithValue("@plataformaId", s.PlataformaId);
            cmd.Parameters.AddWithValue("@anio", s.Anio);
            cmd.Parameters.AddWithValue("@temporadas", s.Temporadas);
            cmd.Parameters.AddWithValue("@nota", s.Nota);
            cmd.Parameters.AddWithValue("@estado", s.Estado);
            cmd.Parameters.AddWithValue("@sinopsis", s.Sinopsis ?? "");
        }
    }
}
