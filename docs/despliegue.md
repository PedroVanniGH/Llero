# Despliegue de Llero (producción)

Cómo está publicada la API y cómo volver a publicarla. **Acá no hay ningún secreto**: los valores reales están solo
en la configuración de Azure y en cron-job.org.

## Qué hay en producción

| Pieza | Dónde | Datos |
|---|---|---|
| API | Azure App Service `llero-api` | Plan F1 (gratis), Windows, .NET 10, región **Brazil South** |
| URL | `https://llero-api-ddc8hhgzfneqgkbz.brazilsouth-01.azurewebsites.net/` | La usa la App compilada en Release (`ConfiguracionApi`) |
| Base de datos | Neon, proyecto `llero-produccion`, base `llero_produccion` | Región **AWS São Paulo** (cerca de la API). Separada de la de desarrollo (proyecto `Llero`, Ohio) |
| Revisión de tomas | cron-job.org, cada 5 minutos | `POST /revisar-tomas` con el encabezado `X-Clave-Revision` |

## Configuración en Azure (Variables de entorno)

En Azure los `:` de la configuración se escriben `__` (doble guion bajo). Los valores van **sin comillas**.

| Pestaña | Nombre | Qué es |
|---|---|---|
| Configuración de aplicación | `Jwt__Clave` | Clave para firmar los tokens. **Distinta** de la de desarrollo |
| Configuración de aplicación | `Jwt__Emisor` | Igual que en desarrollo |
| Configuración de aplicación | `Jwt__Audiencia` | Igual que en desarrollo |
| Configuración de aplicación | `Cron__ClaveSecreta` | La misma clave que usa cron-job.org en `X-Clave-Revision` |
| Cadenas de conexión | `BaseDeDatos` (tipo **Custom**) | Cadena .NET de `llero_produccion` |

## Publicar una versión nueva (automático)

Al mergear a main un cambio en `src/Llero.Api`, `src/Llero.Dominio` o `tests`, GitHub Actions
(`.github/workflows/publicar-api.yml`) corre los tests y, si pasan, publica la API en Azure. Se ve en la pestaña
**Actions** del repositorio. También se puede correr a mano con **Run workflow**.

- **Las migraciones siguen siendo a mano:** si el cambio trae una migración nueva, aplicarla a producción
  (paso 1 de abajo) **antes** de mergear, o la API publicada va a fallar al usar las tablas nuevas.
- **Credencial:** el secreto `AZURE_WEBAPP_PUBLISH_PROFILE` del repositorio (Settings → Secrets and variables →
  Actions) tiene el perfil de publicación de la Web App. Si se filtra o deja de funcionar: en Azure, Información
  general → **Restablecer perfil de publicación**, descargarlo de nuevo y reemplazar el secreto.

## Publicar una versión nueva (manual)

Sirve si GitHub Actions no anda o para publicar algo sin mergear.


1. **Migraciones nuevas primero.** Si el cambio trae migraciones, aplicarlas a producción antes de subir la API:

   ```
   dotnet ef database update --project src/Llero.Api --connection "CADENA-DE-PRODUCCION"
   ```

2. **Generar el paquete** desde la carpeta `Llero`, fuera del repositorio:

   ```
   dotnet publish src/Llero.Api -c Release -o ../publicacion/api
   ```

   Comprimir el **contenido** de `publicacion/api` (no la carpeta) en `llero-api.zip`.

3. **Subirlo:** en Azure → Web App → Herramientas avanzadas → Ir → Tools → Zip Push Deploy → arrastrar el `.zip`.

4. **Probar:** `POST /revisar-tomas` sin clave tiene que responder **401**, e ingresar con una cuenta inexistente
   también **401** (si da **500**, la API no llega a la base: revisar la cadena de conexión).


## Planes gratuitos: qué esperar

- La API y la base "se duermen" sin uso: el primer pedido puede tardar 5 a 10 segundos. El cron cada 5 minutos
  ayuda a que la API no llegue a dormirse.
- Las alarmas del celular **no dependen** del servidor: suenan aunque la API esté caída.
