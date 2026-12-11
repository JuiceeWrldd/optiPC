# OptiPC

Optimizador de Windows 10/11 con interfaz gráfica, hecho en C# + WPF sobre .NET 10.

- Cada ajuste está marcado como **Seguro**, **Precaución** o **Riesgoso**, con una explicación honesta de su contra.
- Antes de cambiar algo guarda el valor original, para poder **deshacerlo**.
- Detecta el hardware y oculta los ajustes que no aplican al equipo.
- Registra cada acción en `%LOCALAPPDATA%\OptiPC\log.txt`.

## 100 % local

OptiPC no se conecta a internet ni a ningún servidor, no descarga nada y no envía telemetría.
No usa paquetes NuGet: solo lo que trae .NET.

## Cómo compilarla

Requisitos: Windows 10/11 y el [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/JuiceeWrldd/optiPC.git
cd optiPC
dotnet build src\OptiPC\OptiPC.csproj -c Release
```

El ejecutable queda en `src\OptiPC\bin\Release\net10.0-windows\OptiPC.exe`.
Para usarlo en otro equipo, ese equipo necesita el .NET 10 Desktop Runtime.

## Licencia

Licencia: Apache-2.0
