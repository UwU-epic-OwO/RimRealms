$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -Path "$PSScriptRoot/Folio.cs" -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus','System.ComponentModel.Primitives','System.ObjectModel','System.ComponentModel.TypeConverter'
[Folio]::Main()
