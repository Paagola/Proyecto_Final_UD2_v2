namespace SeriesApp.Models
{
    public class Serie
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public int PlataformaId { get; set; }
        public string PlataformaNombre { get; set; }
        public int Anio { get; set; }
        public int Temporadas { get; set; }
        public double Nota { get; set; }
        public string Estado { get; set; }
        public string Sinopsis { get; set; }

        // Estas propiedades son solo para que la lista se vea mejor
        public string EstadoColor
        {
            get
            {
                if (Estado == "Viendo") return "#F39C12";
                if (Estado == "Vista") return "#27AE60";
                return "#7F8C8D";
            }
        }

        public string EstadoIcono
        {
            get
            {
                if (Estado == "Viendo") return "";   // play
                if (Estado == "Vista") return "";    // check
                return "";                           // reloj
            }
        }

        public string Resumen
        {
            get { return Anio + " | " + Temporadas + " temp. | Nota " + Nota.ToString("0.0"); }
        }
    }
}
