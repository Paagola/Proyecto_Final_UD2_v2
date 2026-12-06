# Mi Catálogo de Series (Proyecto Final UD2)

Aplicación de escritorio **WPF (.NET 8) + SQLite** para gestionar un catálogo personal de series organizadas por plataforma.

## Tema elegido
Catálogo de series y de las plataformas donde se ven (Netflix, HBO Max, Disney+, Prime Video). Cada serie tiene un estado (Pendiente, Viendo o Vista) para saber cómo voy con ella.

## Tablas (relación 1:N)

**Plataformas** (tabla principal)
| Campo | Tipo |
|---|---|
| Id | INTEGER PRIMARY KEY AUTOINCREMENT |
| Nombre | TEXT NOT NULL |

**Series** (tabla secundaria)
| Campo | Tipo |
|---|---|
| Id | INTEGER PRIMARY KEY AUTOINCREMENT |
| Nombre | TEXT NOT NULL |
| PlataformaId | INTEGER NOT NULL (FK → Plataformas.Id) |
| Anio | INTEGER |
| Temporadas | INTEGER |
| Nota | REAL (0–10) |
| Estado | TEXT (Pendiente / Viendo / Vista) |
| Sinopsis | TEXT |

Una plataforma tiene muchas series; cada serie pertenece a una sola plataforma. Las tablas se crean desde C# con `CREATE TABLE IF NOT EXISTS` y la base de datos se rellena con datos de ejemplo si está vacía. El archivo `series.db` se incluye en el proyecto.

## Modelo entidad-relación

```mermaid
erDiagram
    PLATAFORMAS ||--o{ SERIES : "tiene"
    PLATAFORMAS {
        INTEGER Id PK
        TEXT Nombre
    }
    SERIES {
        INTEGER Id PK
        TEXT Nombre
        INTEGER PlataformaId FK
        INTEGER Anio
        INTEGER Temporadas
        REAL Nota
        TEXT Estado
        TEXT Sinopsis
    }
```

Cardinalidad 1:N. Una plataforma puede tener varias series (0 o más) y cada serie pertenece a una única plataforma.

## Funcionalidades
- **Listado principal** de plataformas (`ItemsSource`, `DisplayMemberPath`, `SelectedValuePath`).
- **Listado sincronizado**: al seleccionar una plataforma (`SelectionChanged`) se cargan sus series con `WHERE PlataformaId = @plataformaId`.
- **Panel de edición** con TextBox, ComboBox (plataforma y estado), campos numéricos (año, temporadas, nota) y sinopsis multilínea.
- **CRUD completo** en las dos tablas, siempre con consultas parametrizadas.
- **Filtros**: búsqueda por texto en el nombre y filtro por estado, combinables con la plataforma seleccionada.
- **Validaciones**: nombre y plataforma obligatorios, año 1900–2100, temporadas ≥ 1, nota 0–10. `MessageBox` al añadir, actualizar y eliminar. No se puede borrar una plataforma que tenga series.

## Justificación del diseño visual
- **Colores**: fondo gris suave (`#F4F6F9`), paneles blancos para los listados y panel de edición en crema (`#FFF8E7`) para diferenciarlo. Botones verde (añadir), azul (guardar/actualizar) y rojo (eliminar). Cada estado tiene su color: naranja = Viendo, verde = Vista, gris = Pendiente.
- **Iconos**: Segoe MDL2 Assets en cabecera, títulos, botones y en cada serie según su estado (play, check, reloj).
- **Distribución**: `Grid` de 3 columnas (plataformas | series | edición), con `Margin="5"` y espaciado uniforme.
- **Tipografía**: `FontSize` 14 en controles, títulos en negrita de 16 y cabecera de 22.
- **Usabilidad**: tooltips en los controles principales, contador de resultados y título dinámico del listado.

## Capturas
> Añadir aquí las capturas (carpeta `capturas/`):
> 1. Listado principal (plataformas)
> 2. Listado secundario (series de una plataforma)
> 3. Panel de edición
> 4. Filtrado o búsqueda
> 5. CRUD en funcionamiento (mensajes al añadir, actualizar y eliminar)

## Cómo ejecutarlo
1. Abrir `SeriesApp.csproj` en Visual Studio 2022 (Windows) con la carga de trabajo «Desarrollo de escritorio con .NET».
2. Restaurar paquetes NuGet (`Microsoft.Data.Sqlite`) y pulsar F5.
