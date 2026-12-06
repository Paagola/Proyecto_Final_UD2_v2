# Prueba de la aplicacion: la abre, hace cosas con los controles y guarda capturas.
# Comprueba tambien la base de datos al terminar cada operacion.
param(
    [string]$Exe,
    [string]$Salida = "capturas"
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing

Add-Type @"
using System;
using System.Runtime.InteropServices;
public class Win32 {
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
"@

$AE = [System.Windows.Automation.AutomationElement]
$null = New-Item -ItemType Directory -Force -Path $Salida
$Salida = (Resolve-Path $Salida).Path
$exeCompleto = (Resolve-Path $Exe).Path
$db = Join-Path (Split-Path $exeCompleto) "series.db"

function Esperar([int]$ms = 800) { Start-Sleep -Milliseconds $ms }

function Buscar($raiz, [string]$id) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::AutomationIdProperty, $id)
    for ($i = 0; $i -lt 20; $i++) {
        $e = $raiz.FindFirst('Descendants', $cond)
        if ($e) { return $e }
        Start-Sleep -Milliseconds 300
    }
    throw "No encuentro el control $id"
}

function Capturar($el, [string]$nombre) {
    $h = [IntPtr]$el.Current.NativeWindowHandle
    $r = New-Object Win32+RECT
    [Win32]::GetWindowRect($h, [ref]$r) | Out-Null
    $bmp = New-Object System.Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [Win32]::PrintWindow($h, $hdc, 2) | Out-Null
    $g.ReleaseHdc($hdc)
    $g.Dispose()
    $bmp.Save((Join-Path $Salida "$nombre.png"))
    $bmp.Dispose()
    Write-Host "captura: $nombre"
}

function Clic($el) {
    $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Esperar
}

function Escribir($el, [string]$texto) {
    $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($texto)
    Esperar
}

function Elementos($lista) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem)
    return $lista.FindAll('Children', $cond)
}

function Elegir($lista, [int]$indice) {
    $items = Elementos $lista
    if ($items.Count -le $indice) { throw "La lista solo tiene $($items.Count) elementos" }
    $items[$indice].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Esperar
}

# Espera a que salga un MessageBox, lo captura y pulsa el boton indicado.
# Los MessageBox son ventanas de clase #32770 que cuelgan del escritorio.
function Dialogo($ventana, [string]$captura, [string[]]$botones) {
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::ClassNameProperty, "#32770")
    $dlg = $null
    for ($i = 0; $i -lt 20 -and -not $dlg; $i++) {
        $todos = $AE::RootElement.FindAll('Children', $cond)
        foreach ($d in $todos) {
            if ($d.Current.ProcessId -eq $proc.Id) { $dlg = $d }
        }
        if (-not $dlg) { Start-Sleep -Milliseconds 300 }
    }
    if (-not $dlg) {
        Write-Host "--- ventanas del escritorio de mi proceso ---"
        foreach ($d in $AE::RootElement.FindAll('Children', [System.Windows.Automation.Condition]::TrueCondition)) {
            if ($d.Current.ProcessId -eq $proc.Id) { Write-Host ("   {0} | {1} | {2}" -f $d.Current.ControlType.ProgrammaticName, $d.Current.ClassName, $d.Current.Name) }
        }
        Write-Host "--- hijos de la ventana principal ---"
        foreach ($d in $ventana.FindAll('Children', [System.Windows.Automation.Condition]::TrueCondition)) {
            Write-Host ("   {0} | {1} | {2}" -f $d.Current.ControlType.ProgrammaticName, $d.Current.ClassName, $d.Current.Name)
        }
        throw "No salio el mensaje esperado ($captura)"
    }
    Esperar 500
    Capturar $dlg $captura
    $todo = $dlg.FindAll('Descendants', [System.Windows.Automation.Condition]::TrueCondition)
    $botonesDlg = @()
    foreach ($x in $todo) {
        Write-Host ("   {0} | {1} | {2}" -f $x.Current.ControlType.ProgrammaticName, $x.Current.ClassName, $x.Current.Name)
        if ($x.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button) { $botonesDlg += $x }
    }
    foreach ($b in $botonesDlg) {
        if ($botones -contains $b.Current.Name) { Clic $b; return }
    }
    throw "No encuentro el boton en el mensaje"
}

function ConsultaDb([string]$sql) {
    $py = "import sqlite3,sys; print(sqlite3.connect(sys.argv[1]).execute(sys.argv[2]).fetchone()[0])"
    return (python -c $py $db $sql).Trim()
}

function Comprobar([string]$descripcion, $obtenido, $esperado) {
    if ("$obtenido" -ne "$esperado") { throw "FALLO: $descripcion (esperado $esperado, obtenido $obtenido)" }
    Write-Host "ok: $descripcion"
}

# ---------- arranque ----------
$proc = Start-Process $exeCompleto -PassThru
try {
    for ($i = 0; $i -lt 30 -and $proc.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 500; $proc.Refresh() }
    if ($proc.MainWindowHandle -eq 0) { throw "La aplicacion no abrio ninguna ventana" }
    Esperar 2000
    $win = $AE::FromHandle($proc.MainWindowHandle)

    $lstPlat = Buscar $win "lstPlataformas"
    $lstSeries = Buscar $win "lstSeries"

    Comprobar "al abrir hay 4 plataformas" (Elementos $lstPlat).Count 4
    Comprobar "al abrir salen las 6 series" (Elementos $lstSeries).Count 6
    Capturar $win "01_listado_principal"

    # plataformas ordenadas por nombre: Disney+, HBO Max, Netflix, Prime Video
    Elegir $lstPlat 2
    Comprobar "Netflix tiene 2 series" (Elementos $lstSeries).Count 2
    Capturar $win "02_listado_secundario"

    Elegir $lstSeries 0
    Capturar $win "03_panel_edicion"

    # filtro por texto
    $busca = Buscar $win "txtBuscar"
    Escribir $busca "dark"
    Comprobar "buscar 'dark' deja 1 serie" (Elementos $lstSeries).Count 1
    Capturar $win "04_filtro"
    Escribir $busca ""

    # ---------- alta ----------
    Clic (Buscar $win "btnNueva")
    Escribir (Buscar $win "txtNombre") "Serie de prueba"
    Escribir (Buscar $win "txtAnio") "2024"
    Escribir (Buscar $win "txtTemporadas") "2"
    Escribir (Buscar $win "txtNota") "7,5"
    Clic (Buscar $win "btnGuardar")
    Dialogo $win "05_crud_anadir" @("OK", "Aceptar")
    Comprobar "se ha insertado la serie" (ConsultaDb "SELECT COUNT(*) FROM Series WHERE Nombre='Serie de prueba'") 1

    # ---------- modificacion ----------
    Escribir $busca "prueba"
    Elegir $lstSeries 0
    Escribir (Buscar $win "txtNota") "9,5"
    Clic (Buscar $win "btnGuardar")
    Dialogo $win "06_crud_actualizar_confirmar" @("Yes", "Sí", "Si")
    Dialogo $win "07_crud_actualizar" @("OK", "Aceptar")
    Comprobar "la nota se ha actualizado" (ConsultaDb "SELECT Nota FROM Series WHERE Nombre='Serie de prueba'") 9.5

    # ---------- validacion ----------
    Clic (Buscar $win "btnNueva")
    Clic (Buscar $win "btnGuardar")
    Dialogo $win "08_validacion_nombre_vacio" @("OK", "Aceptar")
    Comprobar "no se inserta nada con el nombre vacio" (ConsultaDb "SELECT COUNT(*) FROM Series") 7

    # ---------- baja ----------
    Elegir $lstSeries 0
    Clic (Buscar $win "btnEliminar")
    Dialogo $win "09_crud_eliminar_confirmar" @("Yes", "Sí", "Si")
    Dialogo $win "10_crud_eliminar" @("OK", "Aceptar")
    Comprobar "la serie se ha borrado" (ConsultaDb "SELECT COUNT(*) FROM Series WHERE Nombre='Serie de prueba'") 0

    # ---------- plataforma con series no se puede borrar ----------
    Escribir $busca ""
    Elegir $lstPlat 2
    Clic (Buscar $win "btnDelPlataforma")
    Dialogo $win "11_plataforma_con_series" @("OK", "Aceptar")
    Comprobar "la plataforma con series sigue ahi" (ConsultaDb "SELECT COUNT(*) FROM Plataformas") 4

    Write-Host "TODAS LAS PRUEBAS BIEN"
}
finally {
    if (-not $proc.HasExited) { Stop-Process -Id $proc.Id -Force }
}
