# Llero

Llero es un organizador de medicamentos para Android que imita un pastillero de cajitas físico. Permite cargar los medicamentos de la semana, recibir alarmas cuando es hora de tomarlos y registrar si se tomaron o no.

## Requisitos para compilar

- [.NET SDK 10](https://dotnet.microsoft.com/download) (versión 10.0.401 o superior)
- Carga de trabajo MAUI para Android: `dotnet workload install maui-android`
- Emulador Android (API 21 o superior) o dispositivo físico con USB debugging habilitado
- Visual Studio 2022 v17.x o Rider (opcional, se puede trabajar con VS Code + extensiones)

## Cómo clonar y abrir

```bash
git clone https://github.com/PedroVanniGH/Llero.git
cd Llero
dotnet restore
dotnet build
```

Para abrir en Visual Studio: doble clic en `Llero.sln`.

## Configuración de secretos locales

Los secretos **nunca** van al repositorio. Usá User Secrets para la API:

```bash
cd src/Llero.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:BaseDeDatos" "Host=...;Database=...;Username=...;Password=..."
dotnet user-secrets set "Jwt:Clave" "tu-clave-secreta"
dotnet user-secrets set "Cron:ClaveSecreta" "tu-clave-cron"
```

Copiá `src/Llero.Api/appsettings.example.json` a `appsettings.Development.json` y completá los valores no secretos.

## Correr los tests

```bash
dotnet test
```

## Flujo de trabajo con ramas

```
main          → rama protegida, solo acepta Pull Requests con 1 aprobación
feature/HU-XX-descripcion  → rama de funcionalidad (creada desde main actualizada)
fix/descripcion            → rama de corrección de bugs
```

**Pasos para cada tarea:**

1. Actualizá main: `git checkout main && git pull`
2. Creá tu rama: `git checkout -b feature/HU-01-nombre`
3. Hacé commits chicos y descriptivos en español
4. Al terminar, abrí un Pull Request hacia main que referencie el Issue (`Closes #N`)
5. Pedí revisión a un compañero (mínimo 1 aprobación)
6. Merge solo desde GitHub, nunca a mano

**Nunca hagas commit ni push directo a main.**

## Estructura del proyecto

```
Llero/
├── src/
│   ├── Llero.App/       (.NET MAUI Android — pantallas y lógica de UI)
│   ├── Llero.Api/       (ASP.NET Core Web API)
│   └── Llero.Dominio/   (biblioteca de clases — entidades, reglas, excepciones)
├── tests/
│   └── Llero.Dominio.Tests/  (xUnit)
└── docs/
    ├── consigna/        (PDF de la consigna)
    ├── sprints/         (planning, seguimiento, review, retrospectiva por sprint)
    ├── diseno/          (capturas del prototipo)
    └── declaracion-ia.md
```
