$ErrorActionPreference = 'Continue'
Write-Host 'EH721 - diagnostico USB y COM. No instala controladores.'
Write-Host 'Desconecte el cable USB de datos del plotter y pulse Enter.'
Read-Host | Out-Null
$before = @(Get-PnpDevice -PresentOnly | Select-Object -ExpandProperty InstanceId)
Write-Host 'Conecte el plotter y enciendalo. Espere 5 segundos y pulse Enter.'
Read-Host | Out-Null
$after = @(Get-PnpDevice -PresentOnly)
$added = @($after | Where-Object {$_.InstanceId -notin $before})
$ports = @($after | Where-Object {$_.Class -eq 'Ports'})
$items = @($added + $ports | Sort-Object InstanceId -Unique)
$result = foreach($d in $items) {
  $hw = (Get-PnpDeviceProperty -InstanceId $d.InstanceId -KeyName 'DEVPKEY_Device_HardwareIds' -ErrorAction SilentlyContinue).Data
  $id = ($hw -join '; ')+' '+$d.InstanceId
  $family = switch -Regex ($id) {
    'VID_1A86' {'WCH CH340/CH341 (compruebe PID y modelo)';break}
    'VID_0403' {'FTDI (compruebe PID y modelo)';break}
    'VID_10C4' {'Silicon Labs CP210x (compruebe PID y modelo)';break}
    'VID_067B' {'Prolific PL2303 (compruebe PID y modelo)';break}
    default {'No identificado / posible controlador nativo'}
  }
  [pscustomobject]@{Nombre=$d.FriendlyName; Clase=$d.Class; Estado=$d.Status; Instancia=$d.InstanceId; HardwareIDs=($hw -join '; '); FamiliaOrientativa=$family}
}
$path=Join-Path ([Environment]::GetFolderPath('Desktop')) 'EH721_Diagnostico_USB.txt'
$text = $result | Format-List | Out-String -Width 240
if (!$items.Count) {$text='No se detectaron dispositivos nuevos ni puertos COM. Revise cable, alimentacion y conector.'}
$text | Tee-Object -FilePath $path
Write-Host "Reporte: $path"
Write-Host 'No fuerce drivers ni use versiones de sitios no oficiales.'
Read-Host 'Pulse Enter para cerrar'
