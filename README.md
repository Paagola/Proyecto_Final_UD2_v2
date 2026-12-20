# Mi Catálogo de Series (Proyecto Final UD2)

**Autor:** Víctor Pagola del Pino  
**Módulo:** Desarrollo de Interfaces, 2º DAM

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

## Diseño previo

- Wireframe de la ventana: [docs/wireframe.png](docs/wireframe.png)
- Documento con wireframe y diseño de tablas: [docs/diseno_proyecto.pdf](docs/diseno_proyecto.pdf)

## Modelo entidad-relación

![Modelo entidad-relación](docs/modelo_er.png)

El mismo diagrama en Mermaid (GitHub lo dibuja solo). También está en [docs/modelo_er.svg](docs/modelo_er.svg).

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

Capturas de la aplicación en ejecución (carpeta `capturas/`).

**Listado principal (plataformas y todas las series)**

![Listado principal](capturas/01_listado_principal.png)

**Listado secundario: series de la plataforma seleccionada**

![Listado secundario](capturas/02_listado_secundario.png)

**Panel de edición**

![Panel de edición](capturas/03_panel_edicion.png)

**Filtro por texto**

![Filtro](capturas/04_filtro.png)

**CRUD en funcionamiento**

| Añadir | Actualizar (confirmación) | Actualizar |
|---|---|---|
| ![Añadir](capturas/05_crud_anadir.png) | ![Confirmar](capturas/06_crud_actualizar_confirmar.png) | ![Actualizado](capturas/07_crud_actualizar.png) |

| Eliminar (confirmación) | Eliminar | Validación: nombre vacío |
|---|---|---|
| ![Confirmar](capturas/09_crud_eliminar_confirmar.png) | ![Eliminada](capturas/10_crud_eliminar.png) | ![Validación](capturas/08_validacion_nombre_vacio.png) |

**Plataforma con series: no se deja borrar**

![Plataforma con series](capturas/11_plataforma_con_series.png)

## Estructura del proyecto

```
SeriesApp.sln            solución de Visual Studio
SeriesApp.csproj
series.db                base de datos SQLite (Copy to Output Directory = Copy if newer)
App.xaml / App.xaml.cs   arranque y estilos comunes (títulos, botones, iconos)
Models/                  clases Plataforma y Serie
Data/Database.cs         clase Database: crea las tablas y hace todas las consultas SQL
Views/MainWindow.xaml    ventana principal (listados, filtros y panel de edición)
capturas/                capturas de la aplicación usadas en este README
docs/                    wireframe, diagrama entidad-relación y documento de diseño
```

## Cómo ejecutarlo
1. Abrir `SeriesApp.sln` en Visual Studio 2022 (Windows) con la carga de trabajo «Desarrollo de escritorio con .NET».
2. Pulsar F5. El paquete NuGet `Microsoft.Data.Sqlite` se restaura solo al compilar; no hace falta instalar nada a mano.
3. La aplicación abre `series.db` desde la carpeta de salida (`bin/...`). Si el archivo no existe, crea las tablas y mete datos de ejemplo.
