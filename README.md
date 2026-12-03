# SmartPantry

Aplicación integradora de la asignatura **Desarrollo de Software (UTN FRCU), ciclo lectivo 2026 — Grupo 08**.

SmartPantry ayuda a ordenar la despensa de casa: qué productos hay, cuáles están vencidos o por vencer y cuáles conviene revisar según los alérgenos e ingredientes que cada usuario quiere vigilar. Los datos de los productos vienen de **Open Food Facts**, una base colaborativa. SmartPantry **no ofrece consejo médico**: sus advertencias son orientativas.

**Documentación en la Wiki**
- [Modelo de Dominio](https://github.com/DS2026-G08/SmartPantry/wiki/Modelo-de-Dominio): Aggregates, relaciones e invariantes.
- [Arquitectura y Despliegue](https://github.com/DS2026-G08/SmartPantry/wiki/Arquitectura-y-Despliegue): capas, componentes y entornos.
- [Documento técnico](https://github.com/DS2026-G08/SmartPantry/wiki/Documento-técnico): stack, integración, seguridad, decisiones por funcionalidad y limitaciones.

## 📑 Contenido
- [Requisitos previos](#-requisitos-previos)
- [Puesta en marcha](#-puesta-en-marcha)
- [Variables de configuración](#-variables-de-configuración)
- [Funcionalidades](#-funcionalidades)
- [Evidencia de la integración con Open Food Facts](#-evidencia-de-la-integración-con-open-food-facts)
- [Pruebas y CI](#-pruebas-y-ci)

## 📌 Requisitos previos
- **IDE:** Visual Studio 2022 o 2026, con la carga de trabajo "Desarrollo de ASP.NET y web".
- **.NET SDK:** 10.0.
- **Node.js:** 24 o superior, y **Yarn** 1.22.x.
- **Base de datos:** SQL Server 2022 o 2025 (Developer o Express) instalado como **instancia predeterminada**, para que responda en `localhost`.
- **Herramientas:** SQL Server Management Studio (SSMS), ABP Studio y Git.

## 🚀 Puesta en marcha

### 1. Clonar el repositorio
```bash
git clone https://github.com/DS2026-G08/SmartPantry.git
```

### 2. Certificado HTTPS de desarrollo (una sola vez por PC)
El backend corre en `https://localhost:44312`. Para que el navegador confíe en él:
```bash
dotnet dev-certs https --trust
```

### 3. Base de datos
1. Verificar que el servicio de SQL Server esté corriendo (`MSSQLSERVER`).
2. Si la instancia no es la predeterminada, ajustar `ConnectionStrings:Default` (ver [Variables de configuración](#-variables-de-configuración)).
3. Correr **DbMigrator desde su carpeta**: crea la base, aplica las migraciones y carga los datos iniciales (usuario `admin`, permisos y clientes de OpenIddict).
   ```bash
   cd src/SmartPantry.DbMigrator
   dotnet run
   ```
   Termina con *"Successfully completed host database migrations"*. Si se ejecuta desde otra carpeta, no encuentra su `appsettings.json` y falla con *"No se ha inicializado la propiedad ConnectionString"*.

Hay que volver a correr DbMigrator después de traer una migración nueva o un permiso nuevo.

### 4. Backend (Host)
- **Visual Studio:** establecer `SmartPantry.HttpApi.Host` como proyecto de inicio, elegir el perfil `SmartPantry.HttpApi.Host` y ejecutar (Ctrl+F5).
- **Consola:**
  ```bash
  cd src/SmartPantry.HttpApi.Host
  dotnet run
  ```

Swagger queda disponible en `https://localhost:44312/swagger`.

### 5. Frontend (Angular)
```bash
cd angular
yarn install
yarn start
```
La aplicación queda en `http://localhost:4200`. Se ingresa con el usuario `admin` que crea DbMigrator, con la contraseña inicial de la plantilla de ABP; conviene cambiarla desde "Administrar cuenta".

## 🔧 Variables de configuración

| Variable | Dónde | Para qué |
|---|---|---|
| `ConnectionStrings:Default` | `appsettings.json` del Host y de DbMigrator | Base SQL Server (por defecto `Server=localhost;Database=SmartPantry;Trusted_Connection=True;TrustServerCertificate=true`) |
| `App:SelfUrl`, `App:AngularUrl`, `App:CorsOrigins`, `App:RedirectAllowedUrls` | `appsettings.json` del Host | URLs del backend y del front, orígenes permitidos por CORS y redirecciones del login |
| `AuthServer:Authority`, `AuthServer:RequireHttpsMetadata`, `AuthServer:SwaggerClientId` | `appsettings.json` del Host | Servidor de identidad (OpenIddict) y cliente de Swagger |
| `AuthServer:CertificatePassPhrase` | `appsettings.json` del Host | Contraseña del certificado de firma de OpenIddict (**secreto**) |
| `StringEncryption:DefaultPassPhrase` | `appsettings.json` del Host | Cifrado de textos de ABP (**secreto**) |
| `OpenIddict:Applications` | `appsettings.json` de DbMigrator | Clientes `SmartPantry_App` (Angular) y `SmartPantry_Swagger`, con sus URLs |
| `apis.default.url`, `oAuthConfig.issuer`, `oAuthConfig.clientId` | `angular/src/environments/environment*.ts` | A qué backend y servidor de identidad se conecta el front |
| URL base, tiempo máximo (15 s) y `User-Agent` de Open Food Facts | Fijos en `SmartPantryHttpApiHostModule.cs` | La consulta es pública: no hay claves. Mejora posible: pasarlos a `appsettings.json` como `OpenFoodFacts:*` |

Cualquier valor de `appsettings.json` se puede reemplazar con una variable de entorno, usando `__` en lugar de `:` (por ejemplo, `ConnectionStrings__Default`).

### 🔒 Secretos
- `AuthServer:CertificatePassPhrase` y `StringEncryption:DefaultPassPhrase` tienen valor en el `appsettings.json` versionado, como los deja la plantilla de ABP. **Son sólo para desarrollo local.**
- En `stg` y `prod` se cargan **fuera del repositorio**, con variables de entorno (`AuthServer__CertificatePassPhrase`, `StringEncryption__DefaultPassPhrase`) o con `dotnet user-secrets`, y se generan valores propios para cada entorno.
- Nunca se copian contraseñas, tokens, cookies ni passphrases en el código, el README, la Wiki o los PRs.

## 🧩 Funcionalidades

Cada sección resume qué cubre, los endpoints, las decisiones del equipo, el acceso y las pruebas.

| Requerimiento | Sección |
|---|---|
| RF-01, RF-04 | [Login, seguridad y usuarios](#-login-seguridad-y-usuarios-rf-01-rf-04) |
| RF-02 | [Foto de perfil](#-foto-de-perfil-rf-02) |
| RF-03, RF-12 | [Preferencias y advertencias](#-preferencias-y-advertencias-rf-03-rf-12) |
| RF-05 a RF-10 | [Integración con Open Food Facts](#-integración-con-open-food-facts-rf-05-rf-06) y [Catálogo de productos](#-catálogo-de-productos-rf-05-a-rf-10) |
| RF-11 | [Mi despensa](#-mi-despensa-rf-11) |
| RF-13 | [Vencimientos en "Mi despensa"](#-vencimientos-en-mi-despensa-rf-13) |
| RF-14 | [Notas privadas](#-notas-privadas-rf-14) |
| RF-15 | [Tarea periódica de vencimientos](#-tarea-periódica-de-vencimientos-rf-15) |
| HU-05 | [Métricas de integración](#-métricas-de-integración-hu-05) |

### 🔐 Login, seguridad y usuarios (RF-01, RF-04)

El backend usa el login de ABP (Account + Identity) y OpenIddict para emitir y validar los access tokens. No hay login propio: Angular redirige a la pantalla de ABP y vuelve con el token (RF-01).

| Funcionalidad | AppService y método | Endpoint | Acceso |
|---|---|---|---|
| RF-05 consulta externa | `ExternalProductAppService.GetByBarcodeAsync` | `GET /api/app/external-product/by-barcode` | Usuario autenticado |
| RF-08 guardado interno | `ProductAppService.CreateAsync` (y el resto del CRUD) | `POST /api/app/product` | Usuario autenticado |
| RF-04 listado de usuarios | `IdentityUserAppService.GetListAsync` (ABP) | `GET /api/identity/users` | Sólo con permisos de administración (`AbpIdentity.Users`) |

- `ExternalProductAppService` y `ProductAppService` tienen `[Authorize]`; se quitó el `[AllowAnonymous]` transitorio de los TPs anteriores.
- La tarea periódica de vencimientos (RF-15) sigue funcionando sin usuario: no pasa por la API ni usa `ICurrentUser`.
- **Swagger** ofrece dos formas de autorizar: `oidc` (inicia sesión en la pantalla de ABP con el cliente `SmartPantry_Swagger`) y `Bearer` (pegar un access token sin el prefijo `Bearer`).
- Nunca se suben tokens, cookies ni contraseñas al código, al README ni a los PRs.
- **RF-04 (administración de usuarios):** el administrador lista usuarios, cambia su rol y deshabilita cuentas desde **Administración → Identidad**, con las pantallas del módulo Identity de ABP.
- Cada pantalla propia usa `authGuard` y su menú sólo se muestra con sesión. Las de administración usan además `permissionGuard`.

### 👤 Foto de perfil (RF-02)

Completa **RF-02**: el nombre visible y el correo ya se editaban en la pantalla "Administrar cuenta" del módulo Account de ABP (`/account/manage`); ahora cada usuario puede subir una **foto de perfil opcional** desde "Mi perfil".

| Funcionalidad | AppService y método | Endpoint | Cliente Angular |
|---|---|---|---|
| Ver mi foto | `ProfilePhotoAppService.GetAsync` | `GET /api/app/profile-photo` | `ProfilePhotoService.get` (`app/profile`) |
| Subir o reemplazar mi foto | `ProfilePhotoAppService.UploadAsync(IRemoteStreamContent file)` | `POST /api/app/profile-photo/upload` (multipart/form-data, campo `file`) | `ProfilePhotoService.upload` |
| Quitar mi foto | `ProfilePhotoAppService.DeleteAsync` | `DELETE /api/app/profile-photo` | `ProfilePhotoService.delete` |
| Editar nombre y correo | Módulo Account de ABP | `/account/manage` | Botón "Editar nombre y correo" |

**Decisiones del equipo**

| Decisión | Por qué |
|---|---|
| Entidad propia `ProfilePhoto` (`BasicAggregateRoot<Guid>`) con `UserId` (índice único), `ContentType` y `Content` | Una foto por usuario. Guardarla en la base evita sumar el módulo BLOB Storing por un solo archivo |
| Máximo **512 KB**; sólo **JPEG, PNG o WebP** (`ProfilePhotoConsts`) | Una foto de perfil no necesita más, y la base no crece sin control |
| El tipo se decide por los **primeros bytes** del archivo (JPEG `FF D8 FF`, PNG `89 50 4E 47`, WebP `RIFF....WEBP`), no por la extensión ni por el Content-Type | Ambos los controla el cliente: un `.txt` renombrado a `.png` se rechaza |
| Ningún endpoint recibe un id de usuario: todo sale de `ICurrentUser` | Nadie puede leer ni cambiar la foto de otro (regla 3) |
| Sin foto, `GET` responde **404** y la pantalla muestra un avatar con la inicial | RF-02 dice "foto opcional": no tener foto es un estado válido |
| Subir dos veces **reemplaza** la foto | El índice único en `UserId` garantiza una sola fila por usuario |
| Cliente Angular escrito a mano (`ProfilePhotoService` con `RestService`) en lugar del proxy generado | El proxy de ABP no arma bien la subida multipart ni pide la respuesta como Blob |

**Acceso**
- `ProfilePhotoAppService` tiene `[Authorize]`: sin sesión ni token responde **401**.
- La foto se pide con `HttpClient` (`responseType: 'blob'`) y se muestra con `URL.createObjectURL`. Un `<img src="/api/app/profile-photo">` directo no manda el token y respondería 401. La URL se libera con `URL.revokeObjectURL` al reemplazar la foto o al salir de la pantalla.

**Validación:** el dominio (`ProfilePhoto.SetContent`) rechaza archivos vacíos, de más de 512 KB o con una firma que no sea JPEG, PNG ni WebP, con el mensaje localizado `SmartPantry:ProfilePhotos:InvalidImage`. Si la imagen nueva no es válida, la foto anterior queda como estaba. El AppService lee como máximo 512 KB + 1 byte, así no carga a memoria un archivo enorme. La pantalla repite el control de tamaño y tipo para avisar rápido, sin llamar al servidor; el control que vale es el del servidor.

**Pantalla "Mi perfil" (`/profile`):** requiere sesión (`authGuard`, menú visible sólo con sesión). Muestra la foto o un avatar con la inicial, el nombre y el correo, el botón "Editar nombre y correo" (lleva a `/account/manage`), el selector de archivo y los botones "Subir" y "Quitar foto" (este último pide confirmación con `ConfirmationService`). Si la foto no se puede cargar por un error distinto de 404, muestra un aviso con "Reintentar".

**Migración:** `AddProfilePhotos` crea la tabla `AppProfilePhotos` con índice único en `UserId`. Aplicarla con DbMigrator desde `src/SmartPantry.DbMigrator` (`dotnet run`).

**Pruebas:** `ProfilePhotoTests` (Domain: detección de JPEG, PNG y WebP, tamaño máximo, archivo de más de 512 KB, texto con nombre `.png`, archivo vacío, una imagen inválida no cambia la foto anterior, reemplazo y usuario obligatorio), `ProfilePhotoAppService_Tests` (EF Core: subir y leer, subir dos veces deja una sola foto —la última—, texto renombrado a `.png` rechazado sin tocar la foto anterior, más de 512 KB rechazado, aislamiento entre usuarios, borrar y después 404, borrar sin foto) y `ProfileComponent` (Angular: avatar con inicial sin foto, foto como URL de Blob, un archivo grande o que no es imagen no llama al servidor, la subida manda `FormData` con el campo `file`, Quitar pide confirmación y si se cancela no borra, borrar libera la URL, reintentar ante un error).

### 🧾 Preferencias y advertencias (RF-03, RF-12)

Cubre **RF-03** y **RF-12** (HU-01, HU-04): cada usuario declara los alérgenos e ingredientes que quiere vigilar, y el sistema le avisa cuando un producto coincide o no se puede verificar. **Las advertencias son informativas: no son un diagnóstico ni consejo médico** (regla 1).

| Funcionalidad | AppService y método | Endpoint | Proxy | Pantalla |
|---|---|---|---|---|
| RF-03 ver mis preferencias | `DietaryPreferenceAppService.GetAsync` | `GET /api/app/dietary-preference` | `DietaryPreferenceService.get` | Mis preferencias (`/preferences`) |
| RF-03 guardar mis preferencias | `DietaryPreferenceAppService.UpdateAsync` | `PUT /api/app/dietary-preference` | `DietaryPreferenceService.update` | Mis preferencias → Guardar |
| RF-12 al abrir un producto | `ExternalProductAppService.GetByBarcodeAsync` (campo `preferences`) | `GET /api/app/external-product/by-barcode` | `ExternalProductService.getByBarcode` | Detalle de producto |
| RF-12 al agregar a la despensa | `PantryItemAppService.CreateAsync` (campo `preferenceWarning`) | `POST /api/app/pantry-item` | `PantryItemService.create` | Detalle → "Agregar a mi despensa" |
| RF-12 en el listado | `PantryItemAppService.GetListAsync` (campo `preferenceWarning`) | `GET /api/app/pantry-item` | `PantryItemService.getList` | Mi despensa |

**Regla de evaluación** (`PreferenceMatcher`, Domain)

| Situación | Estado | Qué ve el usuario |
|---|---|---|
| No vigila nada | `NoPreferences` | Enlace "Configurar preferencias" |
| Un alérgeno vigilado está en las etiquetas del producto, o una palabra vigilada aparece en los ingredientes | `Match` | Advertencia con cada coincidencia ("Contiene: Leche") |
| Sin coincidencias, pero falta un dato necesario | `NotVerifiable` | "No se puede verificar" y qué dato falta |
| Sin coincidencias y con todos los datos | `NoMatch` | "Sin coincidencias según los datos disponibles" (nunca "apto" ni "seguro") |

- **Alérgenos:** se comparan etiquetas exactas (`en:milk` = `en:milk`). Sólo se pueden vigilar los 14 de `DietaryPreferenceConsts.KnownAllergenTags`, la misma lista que `KNOWN_ALLERGENS` en Angular. Un alérgeno vigilado sólo es verificable si el producto informa al menos un alérgeno: Open Food Facts devuelve la lista vacía tanto si no tiene como si nadie la cargó (regla 2).
- **Palabras de ingredientes:** se buscan dentro del texto de ingredientes sin distinguir mayúsculas, acentos ni espacios repetidos ("azúcar" encuentra "AZUCAR"). Sólo son verificables si el producto tiene ingredientes.
- **Una coincidencia gana:** si hay `Match` se informa aunque falten otros datos, y además se aclara qué no se pudo verificar.
- Es una clase pura: no usa la base ni el usuario actual, así que se prueba con casos fijos.

**Modelo**
- `DietaryPreference` (agregado): una fila por usuario (**índice único en `UserId`**), con los alérgenos, las palabras (hasta 20, de 2 a 50 caracteres, sin repetir) y `ShowAlerts` (encendido por defecto).
- `PreferenceWarning`: una advertencia por ítem de despensa (**índice único en `PantryItemId`**), con estado (`Match` o `NotVerifiable`), coincidencias, datos faltantes e `IsActive`. Igual que en la tarea periódica de vencimientos (RF-15), la misma fila se crea, se actualiza, se desactiva y se reactiva; nunca se duplica. Si se elimina el ítem, se elimina su advertencia.
- Es una entidad aparte de `PantryItemWarning`, porque aquélla exige una fecha de vencimiento.
- `PreferenceWarningManager` (Domain) decide qué advertencias crear, actualizar o desactivar.
- Tablas nuevas: `AppDietaryPreferences`, `AppPreferenceWarnings` (migración `AddDietaryPreferencesAndWarnings`).

**Cuándo se evalúa**
- **Al abrir el detalle:** se calcula en el momento con los mismos datos que se muestran, y **no se guarda**, porque el producto puede no estar en la despensa.
- **Al guardar un producto en el catálogo:** `SaveFromExternalAsync` devuelve, junto con el producto, la comparación de lo que quedó guardado con las preferencias del usuario. Tampoco se guarda: la advertencia se crea al agregarlo a la despensa.
- **Al agregar a la despensa:** se guarda la advertencia del ítem nuevo.
- **Al guardar las preferencias:** se recalculan las advertencias de todos los ítems del usuario. Los consumidos quedan sin advertencia activa.
- **Al consumir un ítem:** su advertencia se desactiva.
- **"Mostrar alertas" apagado:** las preferencias y las advertencias se siguen guardando, pero el servidor no envía `preferences` ni `preferenceWarning`, así que la UI no muestra avisos.

**Acceso**
- `DietaryPreferenceAppService` tiene `[Authorize]`: sin sesión ni token responde **401**.
- Las preferencias **no reciben un id de usuario**: siempre son las de `ICurrentUser`. No hay forma de leer ni cambiar las de otro.
- Al recalcular, sólo se tocan los ítems del usuario actual.

**Validación:** el dominio rechaza, con mensajes localizados, etiquetas fuera de la lista de 14, palabras vacías, de menos de 2 o más de 50 caracteres, repetidas (sin distinguir mayúsculas ni acentos) o más de 20 palabras. La pantalla repite esas reglas por usabilidad y no agrega una palabra inválida.

**Pantallas**
- **Mis preferencias (`/preferences`):** requiere sesión (`authGuard`, menú visible sólo con sesión). Casillas con los 14 alérgenos, una lista de palabras para agregar y quitar, el interruptor "Mostrar alertas en pantalla" y el botón Guardar. Tiene estados de carga y de error con "Reintentar" (`skipHandleError`), y muestra siempre la leyenda de la regla 1.
- **Detalle de producto:** debajo de los datos, un recuadro según el estado (advertencia, no verificable o sin coincidencias), siempre con la leyenda de la regla 1. Si el usuario no tiene preferencias, un enlace para configurarlas.
- **Mi despensa:** una etiqueta "Revisar: Leche, azúcar" en los ítems con coincidencias, o "No verificable".

**Proxies:** los de `@proxy/preferences` y los campos nuevos de `external-products` y `pantries` siguen el formato de `abp generate-proxy`. Con el Host corriendo, volver a ejecutar `abp generate-proxy -t ng` en `angular` actualiza también `generate-proxy.json`.

**Base de datos:** correr `SmartPantry.DbMigrator` para crear las dos tablas nuevas.

**Pruebas:** `PreferenceMatcherTests` y `DietaryPreferenceTests` (Domain), la evaluación al abrir en `ExternalProductAppService_Tests` (Application, sin base) y `DietaryPreferenceAppService_Tests` (EF Core: guardado, validación, aislamiento entre usuarios y advertencias sin duplicados). En Angular, `PreferencesComponent` y los casos nuevos de `ProductDetailComponent` y `PantryComponent`, con el proxy mockeado.

### 🌐 Integración con Open Food Facts (RF-05, RF-06)

Base de **RF-05 (búsqueda por código)**: el backend consulta un producto por código de barras en Open Food Facts (Product Opener API v3) y devuelve un resultado propio. La búsqueda por texto (RF-06), el guardado (RF-08) y las pantallas se describen en [Catálogo de productos](#-catálogo-de-productos-rf-05-a-rf-10).

**Endpoint propio:** `GET /api/app/external-product/by-barcode?Barcode={código}` (8 a 14 dígitos; otro formato devuelve HTTP 400).

| `status` | Significado |
|---|---|
| `1` Found | El proveedor devolvió el producto |
| `2` NotFound | El proveedor no conoce ese código |
| `3` RateLimited | El proveedor limitó temporalmente las consultas (HTTP 429) |
| `4` ServiceUnavailable | El proveedor no respondió, tardó demasiado o devolvió un error |

`name`, `brand` e `imageUrl` son opcionales: si Open Food Facts no informa un dato, queda en `null` (RF-09).

**Diseño**
- `ExternalProductAppService` (Application) depende sólo de `IExternalProductCatalogClient`; no conoce `HttpClient` ni el JSON del proveedor.
- `OpenFoodFactsProductCatalogClient` (HttpApi.Host) arma la ruta v3, interpreta los códigos HTTP y traduce el JSON al DTO interno.
- El cliente se registra con `IHttpClientFactory` en `SmartPantryHttpApiHostModule` (URL base, tiempo máximo de espera de 15 s y `User-Agent` identificable).
- No se usan claves ni credenciales: la consulta es pública.
- Las pruebas del AppService reemplazan el cliente por un mock (NSubstitute) y no dependen de Internet.

### 🔎 Catálogo de productos (RF-05 a RF-10)

Cubre **HU-02** y **HU-03**: buscar un producto por código o por texto, ver su detalle, guardarlo sin duplicados y agregarlo a la despensa. Incluye la pantalla de **RF-10** (agregar a la despensa).

| Funcionalidad | AppService y método | Endpoint | Proxy | Pantalla |
|---|---|---|---|---|
| RF-05 búsqueda por código | `ExternalProductAppService.GetByBarcodeAsync` | `GET /api/app/external-product/by-barcode` | `ExternalProductService.getByBarcode` | Buscar productos → detalle |
| RF-06 búsqueda por texto | `ExternalProductAppService.GetListAsync` | `GET /api/app/external-product` | `ExternalProductService.getList` | Buscar productos |
| RF-07 detalle de producto | `ExternalProductAppService.GetByBarcodeAsync` | `GET /api/app/external-product/by-barcode` | `ExternalProductService.getByBarcode` | Detalle (`/products/:barcode`) |
| RF-08 guardar producto externo | `ProductAppService.SaveFromExternalAsync` | `POST /api/app/product/save-from-external` | `ProductService.saveFromExternal` | Detalle → "Agregar a mi despensa" |
| RF-10 agregar a la despensa | `PantryItemAppService.CreateAsync` | `POST /api/app/pantry-item` | `PantryItemService.create` | Detalle → "Agregar a mi despensa" |

**Integración externa**
- **Por código (RF-05, RF-07):** Product Opener API v3 (`https://world.openfoodfacts.org/api/v3/product/{código}`). Se piden sólo los campos que se usan: nombre, marca, imagen, categorías, ingredientes, alérgenos, Nutri-Score y NOVA.
- **Por texto (RF-06):** Search-a-licious (`https://search.openfoodfacts.org/search?q=…&langs=es`). Busca a la vez por nombre, marca y categoría. El texto del usuario se reduce a letras, números y espacios, para que nunca se interprete como sintaxis de consulta.
- Las dos consultas están detrás de `IExternalProductCatalogClient` (Application). La implementación (`OpenFoodFactsProductCatalogClient`, HttpApi.Host) es la única que conoce las URLs, los códigos HTTP y el JSON del proveedor.
- Cada llamada registra el tipo, el resultado y la duración. No se registran el contenido de la respuesta ni el texto buscado.
- **Paginación:** Search-a-licious pagina por número de página, así que `SkipCount` tiene que ser múltiplo de `MaxResultCount`. Se navega hasta **1.000 resultados**: el proveedor informa hasta 10.000, pero las páginas muy profundas fallan y nadie las recorre.
- **Estados:** las dos operaciones devuelven `Found`, `NotFound`, `RateLimited` (HTTP 429) o `ServiceUnavailable` (sin conexión, timeout o error del proveedor). La pantalla muestra un mensaje distinto para cada uno.

**Datos faltantes (RF-09)**
- Todos los datos de RF-07 son opcionales, **incluida la marca**, que dejó de ser obligatoria porque muchos productos no la traen.
- El Nutri-Score `"unknown"` o `"not-applicable"` y un grupo NOVA fuera de 1-4 se informan como "No informado", no como un valor.
- **Alérgenos:** se guardan las etiquetas canónicas de Open Food Facts (`en:milk`), porque son las que se compararán con las preferencias del usuario. El texto libre cargado por usuarios del proveedor, como `es:Contiene leche`, se descarta. Una lista vacía se muestra como "No informados (eso no significa que no tenga)".
- Los textos de terceros que superan el largo de la columna se recortan en lugar de rechazar el producto.

**Permisos del catálogo**
- El catálogo de productos es compartido: un mismo producto puede estar en las despensas de varios usuarios.
- Consultar, dar de alta y guardar desde Open Food Facts sólo requiere sesión.
- **Editar** (`PUT /api/app/product/{id}`) requiere `SmartPantry.Products.Edit` y **eliminar** (`DELETE /api/app/product/{id}`) requiere `SmartPantry.Products.Delete`. Sin ese permiso responden **403**. Por defecto los tiene sólo el rol `admin`.
- Un producto que está en alguna despensa no se puede eliminar: responde un mensaje localizado en lugar de un error de base de datos.
- En una base local ya creada, hay que volver a correr `SmartPantry.DbMigrator` para que el rol `admin` reciba los permisos nuevos.

**Guardado sin duplicados (RF-08, regla de negocio 4)**
- `AppProducts.Barcode` tiene un **índice único filtrado**: los productos sin código no tienen restricción. El alta y la edición manual validan el código antes de guardar y responden un mensaje localizado si ya existe.
- `SaveFromExternalAsync` recibe **sólo el código**: el servidor vuelve a consultar Open Food Facts y guarda lo que obtiene, sin confiar en datos armados por el navegador.
- **Es repetible:** si el código ya está guardado, devuelve ese producto sin volver a consultar al proveedor. Agregar dos veces el mismo producto crea dos ítems de despensa (por ejemplo, dos unidades con distinto vencimiento), pero un solo producto.
- Si el proveedor no informa el nombre, la pantalla pide que el usuario lo escriba. El sistema nunca lo inventa.

**Pantallas**
- **Buscar productos (`/products`):** un solo campo. Con 8 a 14 dígitos va directo al detalle; con cualquier otro texto busca por nombre, marca o categoría, así que no hace falta conocer códigos. Usa `ListService` para paginar. El texto buscado queda en la URL (`?q=`), así que "Volver a la búsqueda" conserva los resultados.
- **Detalle (`/products/:barcode`):** muestra los datos de RF-07 y el botón "Agregar a mi despensa". El modal pide cantidad, unidad y vencimiento, todos opcionales, con las mismas validaciones que la edición en "Mi despensa".
- Las dos pantallas requieren sesión (`authGuard`, menú visible sólo con sesión) y muestran la leyenda de la fuente: *"Datos de Open Food Facts… SmartPantry no ofrece consejo médico"*.
- **Errores:** la búsqueda y el detalle usan `skipHandleError` y muestran su propio estado con "Reintentar". "Agregar" usa el manejo predeterminado de ABP, que muestra el mensaje del servidor, por ejemplo "Open Food Facts no está disponible", y deja el modal abierto con lo ingresado.

**Base de datos:** la migración `AddProductCatalogDetails` agrega las columnas de RF-07, hace opcional la marca y crea el índice único. Si una base local ya tenía dos productos con el mismo código, la migración falla al crear el índice: hay que borrar o corregir el duplicado y volver a correr `SmartPantry.DbMigrator`.

### 🥫 Mi despensa (RF-11)

Implementa **RF-11** en Angular: listar, editar, marcar como consumidos y eliminar los ítems propios, con **RF-09** aplicado a los datos faltantes. El alta de ítems (**RF-10**) se hace desde el detalle de un producto (ver [Catálogo de productos](#-catálogo-de-productos-rf-05-a-rf-10)).

| Funcionalidad | AppService y método | Endpoint | Proxy (`@proxy/pantries`) |
|---|---|---|---|
| RF-11 listar ítems propios | `PantryItemAppService.GetListAsync` | `GET /api/app/pantry-item` | `PantryItemService.getList` |
| RF-11 ver un ítem | `PantryItemAppService.GetAsync` | `GET /api/app/pantry-item/{id}` | `PantryItemService.get` |
| RF-11 editar cantidad, unidad y vencimiento | `PantryItemAppService.UpdateAsync` | `PUT /api/app/pantry-item/{id}` | `PantryItemService.update` |
| RF-11 marcar como consumido | `PantryItemAppService.ConsumeAsync` | `POST /api/app/pantry-item/{id}/consume` | `PantryItemService.consume` |
| RF-11 eliminar | `PantryItemAppService.DeleteAsync` | `DELETE /api/app/pantry-item/{id}` | `PantryItemService.delete` |
| RF-10 agregar | `PantryItemAppService.CreateAsync` | `POST /api/app/pantry-item` | `PantryItemService.create` (desde el detalle de producto) |

**Acceso**
- `PantryItemAppService` tiene `[Authorize]`: sin sesión ni token responde **401**.
- El propietario sale siempre de `ICurrentUser`. Antes de leer, editar, consumir o eliminar, se busca el ítem **dentro de las despensas del usuario actual**.
- **Un ítem de otro usuario responde 404**, igual que uno inexistente, en todas las operaciones. Así la API no revela que el ítem existe.
- La UI oculta el menú a quien no tiene sesión, pero eso no reemplaza la autorización: la protección está en el servidor.

**Ítems consumidos (regla de negocio 6):** se **conservan como historial**. Por defecto el listado muestra sólo los disponibles; el interruptor "Mostrar consumidos" los agrega al final, atenuados y con la etiqueta "Consumido". Para quitar un ítem de la despensa hay que eliminarlo de forma explícita, con confirmación previa.

**ListService:** el listado es paginado (`PagedResultDto`), así que la pantalla usa `ListService` para la paginación y la recarga después de cada operación.

**Criterio de fechas:** las fechas de vencimiento son días calendario sin hora (`DateOnly` en el BackEnd, `"yyyy-MM-dd"` en el proxy). La UI las muestra con el formato del idioma de la aplicación y las convierte sin pasar por `Date`, para que la zona horaria no corra el día. **Coincide con el criterio de la tarea periódica (RF-15)**, que compara contra el día calendario de Argentina.

**Manejo de errores**
- **Listado:** usa `skipHandleError: true`. La pantalla muestra su propio estado de error con un mensaje localizado y el botón "Reintentar", en lugar del modal global de ABP sobre una pantalla vacía.
- **Editar, consumir y eliminar:** usan el manejo predeterminado de ABP, que muestra el mensaje del servidor de forma comprensible. Si el servidor rechaza una edición, el modal sigue abierto con lo ingresado.
- No se muestran detalles técnicos ni códigos de estado como único mensaje.

**Validación:** el servidor valida cantidad no negativa, unidad de hasta 16 caracteres y fecha válida. El formulario repite esas reglas por usabilidad, con los mensajes localizados de ABP, y no llama al servidor si hay errores.

**Pruebas:** `yarn test --watch=false --browsers=ChromeHeadless` en `angular` (componente con el proxy mockeado) y la suite del BackEnd desde Test Explorer.

### ⏳ Vencimientos en "Mi despensa" (RF-13)

Completa **HU-04** en la parte de vencimientos: la pantalla "Mi despensa" identifica los ítems **vencidos** y **próximos a vencer**, muestra un resumen y permite filtrar sólo esos ítems.

| Funcionalidad | AppService y método | Endpoint | Proxy (`@proxy/pantries`) |
|---|---|---|---|
| Estado de vencimiento de cada ítem | `PantryItemAppService.GetListAsync` / `GetAsync` | `GET /api/app/pantry-item` | `PantryItemDto.expirationStatus` y `daysUntilExpiration` |
| Filtro "Sólo vencidos o por vencer" | `PantryItemAppService.GetListAsync` con `OnlyExpiring = true` | `GET /api/app/pantry-item?OnlyExpiring=true` | `PantryItemService.getList({ onlyExpiring: true })` |
| Resumen por estado | `PantryItemAppService.GetExpirationSummaryAsync` | `GET /api/app/pantry-item/expiration-summary` | `PantryItemService.getExpirationSummary` |

**Umbral y regla (fijados por el equipo):** el umbral es de **3 días** (`ExpirationWarningConsts.ThresholdDays`), con el **día límite incluido**: si hoy es 21/10, un ítem que vence el 24/10 está "por vencer" y uno del 25/10 no. Un ítem que vence **hoy** está "por vencer"; desde el día siguiente está "vencido". El estado se calcula con `ExpirationRule.GetStatus`, que usa el mismo límite que `ExpirationRule.RequiresWarning`, la misma regla de la tarea periódica (RF-15): **un ítem se muestra como vencido o por vencer si y sólo si el worker genera su advertencia**. Una prueba de dominio comprueba esa coincidencia.

| Estado (`ExpirationStatus`) | Cuándo |
|---|---|
| `Expired` | Activo y con fecha anterior a hoy |
| `ExpiringSoon` | Activo y con fecha entre hoy y hoy + 3 días |
| `Ok` | Activo y con fecha posterior al umbral |
| `NoExpirationDate` | Activo y sin fecha: no se inventa un estado (RF-09) |
| `NotApplicable` | Consumido: es historial, su vencimiento no corresponde |

**Criterio de fecha:** "hoy" es el **día calendario de Argentina** (`ArgentinaCalendar`), igual que en el worker. El servidor calcula el estado y los días que faltan; la UI no repite el umbral ni la fecha de hoy, así el resultado no depende del reloj ni de la zona horaria del navegador.

**Acceso**
- Todo sigue bajo `[Authorize]`: sin sesión ni token, la lista y el resumen responden **401**.
- La lista filtrada y el resumen incluyen **sólo ítems del usuario actual** (`ICurrentUser`); los consumidos no se cuentan.

**Pantalla**
- Cada ítem vencido o por vencer tiene una etiqueta ("Vence hoy", "Vence en 2 días", "Venció ayer"…) y un borde de color.
- El resumen muestra cuántos ítems están vencidos y cuántos por vencer, o "Nada vence en los próximos 3 días". Si el resumen falla, se oculta y la lista sigue funcionando.
- Con el filtro activo, "Mostrar consumidos" queda deshabilitado, porque un consumido nunca está por vencer.

**Pruebas:** `ExpirationRuleTests` (Domain: límites, vencido, sin fecha, consumido y coincidencia con `RequiresWarning`), `PantryItemAppService_Tests` (EF Core: estado por ítem, filtro, resumen y aislamiento entre usuarios) y `PantryComponent` (Angular: etiquetas, resumen, filtro y error del resumen, con el proxy mockeado).

**Proxies:** los cambios de `@proxy/pantries` siguen el formato de `abp generate-proxy`. Con el Host corriendo, ejecutar `abp generate-proxy -t ng` en `angular` actualiza también `generate-proxy.json`.

### 📝 Notas privadas (RF-14)

Cubre **RF-14** y **HU-06**: cada usuario puede guardar una nota privada sobre un producto de su despensa, por ejemplo "comprar la versión sin TACC" o "no volver a comprar". Sólo él puede verla y editarla (regla de negocio 3).

| Funcionalidad | AppService y método | Endpoint | Proxy |
|---|---|---|---|
| Ver la nota de un producto | `ProductNoteAppService.GetAsync(productId)` | `GET /api/app/product-note?productId={id}` | `ProductNoteService.get` (`@proxy/product-notes`) |
| Crear o editar la nota | `ProductNoteAppService.UpdateAsync(productId, input)` | `PUT /api/app/product-note?productId={id}` | `ProductNoteService.update` |
| Borrar la nota | `ProductNoteAppService.DeleteAsync(productId)` | `DELETE /api/app/product-note?productId={id}` | `ProductNoteService.delete` |
| Ver la nota en la despensa | `PantryItemAppService.GetListAsync` / `GetAsync` | `GET /api/app/pantry-item` | `PantryItemDto.note` (`@proxy/pantries`) |

**Decisiones del equipo**

| Pregunta | Decisión | Por qué |
|---|---|---|
| ¿A qué se asocia la nota? | A la pareja **usuario + producto**: una nota por producto y por usuario (`ProductNote`, índice único en `OwnerId, ProductId`) | HU-06 habla de "decisiones de compra o consumo": una nota como "no volver a comprar" tiene que seguir ahí cuando se consume o se elimina el ítem |
| ¿Cuándo se puede crear? | Sólo si el producto **está o estuvo** en una despensa del usuario (ítem activo o consumido); si no, **404** | RF-14 dice "sobre un producto de su despensa": no se anota cualquier producto del catálogo. Es el mismo criterio que un ítem ajeno |
| ¿Dos ítems del mismo producto? | **Comparten la nota** | Es el mismo producto; evita notas repetidas o contradictorias |
| ¿Qué pasa al consumir o eliminar el ítem? | **La nota se conserva**. Si el ítem se elimina, la nota queda guardada y vuelve a aparecer cuando el producto se agrega de nuevo | Coincide con la regla 6 (los consumidos se conservan) y con el objetivo de HU-06 |
| ¿Nota vacía? | Guardar un texto vacío **borra la nota** | No hay notas vacías guardadas |
| ¿Largo máximo? | **1.000 caracteres** (`ProductNoteConsts.MaxTextLength`), validado en el dominio, en el DTO y en la base | Alcanza para una nota y se puede validar en el servidor |
| ¿`GetAsync` sin nota? | Devuelve el DTO con `Text = null`, no 404 | El 404 queda reservado para un producto que no está en la despensa del usuario |
| ¿Por qué `productId` va en la consulta? | ABP pone en la ruta sólo un parámetro llamado `id`; para no confundirlo con el id de la nota, el parámetro se llama `productId` | La operación se hace siempre por producto, nunca por id de nota |

**Acceso**
- `ProductNoteAppService` tiene `[Authorize]`: sin sesión ni token, todo responde **401**.
- El dueño sale siempre de `ICurrentUser`; ningún endpoint recibe un id de usuario. La nota se busca siempre con el `OwnerId` del usuario actual, así nadie puede leer, crear, editar ni borrar la nota de otro.
- El texto de la nota no se escribe en ningún log: es un dato privado.

**Pantalla:** en "Mi despensa", cada ítem muestra su nota debajo del producto (en itálica, cortada a 2 líneas; el texto completo aparece al pasar el mouse). El botón "Nota" (o "Editar nota") abre un modal con el texto, un contador de caracteres y "Borrar nota" con confirmación. El texto se muestra siempre con interpolación (`{{ }}`), nunca con `innerHTML`: una nota con código HTML se ve como texto y no se ejecuta.

**Migración:** `AddProductNotes` crea la tabla `AppProductNotes`. Aplicarla con DbMigrator desde `src/SmartPantry.DbMigrator` (`dotnet run`).

**Pruebas:** `ProductNoteTests` (Domain: recorte, vacío, largo máximo), `ProductNoteAppService_Tests` (EF Core: guardar y leer, actualizar sin duplicar, texto vacío, largo máximo, 404 fuera de la despensa, aislamiento entre usuarios, nota conservada al consumir o eliminar, nota en cada ítem del producto) y `PantryComponent` (Angular: nota como texto, modal precargado, largo máximo, guardar, error del servidor y borrado con confirmación).

### ⏰ Tarea periódica de vencimientos (RF-15)

Implementa **RF-15 (tarea periódica)**: un proceso en segundo plano identifica ítems de despensa próximos a vencer y crea o actualiza sus advertencias sin duplicarlas.

**Regla de vencimiento** (`ExpirationRule`)
- **Umbral: 3 días**, con el día límite incluido. Con hoy = 21/10, un ítem que vence el 24/10 tiene advertencia y uno del 25/10 no.
- **Vencidos:** mantienen la advertencia activa hasta que se consuman o se corrija la fecha.
- **Sin fecha o consumidos:** no tienen advertencia; si tenían una, se desactiva.
- **"Hoy" es la fecha calendario de Argentina** (`America/Argentina/Buenos_Aires`), calculada a partir de la hora UTC del servidor (`ArgentinaCalendar`). Las fechas de vencimiento se guardan como `date`, sin hora.

**Modelo mínimo**
- `Pantry` (agregado con `OwnerId`) contiene `PantryItem` (producto, estado y fecha de vencimiento opcional).
- `PantryItemWarning` guarda una advertencia por ítem. Su clave lógica es `PantryItemId + Type`, y la base la refuerza con un **índice único**. La misma fila se actualiza, se desactiva y se reactiva; nunca se crea una segunda.
- Tablas nuevas: `AppPantries`, `AppPantryItems`, `AppPantryItemWarnings`.

**Diseño**
- `ExpirationWarningWorker` (Application, `AsyncPeriodicBackgroundWorkerBase`) decide **cuándo** se ejecuta: corre una vez por hora y también al iniciar el Host. En cada ejecución resuelve el servicio desde el alcance propio de esa ejecución, abre una unidad de trabajo y registra los errores sin detener las ejecuciones siguientes.
- `ExpirationWarningManager` (Domain) decide **qué** advertencias crear, actualizar, reactivar o desactivar. Recibe "hoy" como parámetro, así que se prueba con una fecha controlada y sin esperar el temporizador.
- El propietario sale de los datos persistidos. El worker no usa `ICurrentUser`, porque en segundo plano no hay sesión HTTP.
- **Ejecuciones cercanas:** si dos ejecuciones intentan crear la misma advertencia, el índice único rechaza la segunda, esa ejecución se registra como error y la siguiente encuentra la advertencia ya creada.
- Las pruebas desactivan los background workers (`AbpBackgroundWorkerOptions.IsEnabled = false`), así que CI no espera al worker.

**Datos locales:** al correr `SmartPantry.DbMigrator` se crea una "Despensa de prueba" del usuario `admin`, con un ítem por cada caso de la regla.

La consulta de los ítems vencidos o por vencer desde la pantalla está en [Vencimientos en "Mi despensa"](#-vencimientos-en-mi-despensa-rf-13).

### 📊 Métricas de integración (HU-05)

Cubre **HU-05**: un administrador consulta métricas de las llamadas a Open Food Facts para detectar errores y uso excesivo. También cumple la **regla 5** (las búsquedas externas se registran para métricas) y el RNF de **Observabilidad** (duración, resultado y tipo de cada llamada).

| Funcionalidad | AppService y método | Endpoint | Proxy |
|---|---|---|---|
| Ver las métricas de un período | `IntegrationMetricsAppService.GetAsync(input)` | `GET /api/app/integration-metrics?period=Last7Days` | `IntegrationMetricsService.get` (`@proxy/integration-metrics`) |

`period` acepta `Last24Hours`, `Last7Days` (por defecto) o `Last30Days`. Los períodos en días incluyen hoy completo y empiezan a las 0 h.

**Qué se registra:** `OpenFoodFactsProductCatalogClient` registra cada llamada en la tabla `AppExternalApiCalls` (entidad `ExternalApiCall`) a través de `IExternalApiCallRecorder`. Cada fila tiene el tipo (código de barras o búsqueda por texto), el resultado, el código HTTP, la duración en ms y la fecha. La línea del log `Open Food Facts - ...` se sigue escribiendo igual que antes.

**Decisiones del equipo**

| Pregunta | Decisión | Por qué |
|---|---|---|
| ¿Qué se guarda de cada llamada? | Tipo, resultado, código HTTP, duración y fecha. **No** se guarda el usuario, el código de barras, el texto buscado ni la respuesta | Regla 5: nada de datos de autenticación ni el contenido de la respuesta. El uso excesivo se mide por volumen total, porque Open Food Facts limita a la aplicación, no a cada usuario |
| ¿Qué cuenta como error? | Límite de solicitudes (429), otro HTTP de error, tiempo agotado, sin conexión y respuesta no interpretable. **"No encontrado" no es error** | Un código inexistente es una respuesta válida del proveedor, no una falla de la integración |
| ¿Por qué el registro usa su propia unidad de trabajo? | `IUnitOfWorkManager.Begin(requiresNew: true)` | Cuando Open Food Facts falla, el AppService lanza una `BusinessException` y ABP descarta la unidad de trabajo del request. Sin una propia, justo los errores no quedarían guardados |
| ¿Y si no se puede guardar el registro? | Se escribe un warning en el log y la búsqueda sigue | Las métricas no pueden romper la funcionalidad principal |
| ¿Cómo se calculan? | Con agrupaciones en la base (`GroupBy`, `Count`, `Sum`, `Max`) filtradas por período e índice sobre `CreationTime` | No se traen todas las filas a memoria |
| ¿Se borran los registros viejos? | No por ahora | El volumen de la cursada es chico; queda como mejora |

**Acceso**
- `IntegrationMetricsAppService` tiene `[Authorize(SmartPantryPermissions.IntegrationMetrics.Default)]`: sin sesión responde **401** y un usuario estándar recibe **403**.
- El permiso `SmartPantry.IntegrationMetrics` lo tiene el rol `admin`. En una base ya creada, hay que volver a correr DbMigrator para que ABP se lo otorgue.
- En Angular, la ruta `/admin/integration-metrics` usa `authGuard` y `permissionGuard`, y el menú está dentro de **Administración** con `requiredPolicy`: quien no tiene el permiso no lo ve.

**Pantalla "Métricas de integración":** selector de período, tarjetas con llamadas totales, porcentaje de error, llamadas con límite de solicitudes y duración promedio y máxima, tablas por tipo y por resultado, llamadas por día con una barra proporcional y los últimos 20 errores. Tiene estados de carga, error con reintento y "sin llamadas en el período".

**Migración:** `AddExternalApiCalls` crea la tabla `AppExternalApiCalls`. Aplicarla con DbMigrator desde `src/SmartPantry.DbMigrator` (`dotnet run`).

**Pruebas:** `ExternalApiCallTests` (Domain: datos guardados, duración negativa, qué resultados son error), `ExternalApiCallRecorder_Tests` (EF Core: guarda la llamada y la conserva aunque la unidad de trabajo de afuera no se complete), `IntegrationMetricsAppService_Tests` (EF Core: totales, porcentaje de error y 429, "no encontrado" no cuenta como error, período y días sin llamadas, últimos errores ordenados y limitados, período vacío, permiso exigido) e `IntegrationMetricsComponent` (Angular: período por defecto, totales y tablas, barras por día sin correr la fecha, cambio de período, vacío y error con reintento). Como las pruebas aprueban cualquier permiso (`AddAlwaysAllowAuthorization`), el 403 se verifica a mano con un usuario estándar.

## 📸 Evidencia de la integración con Open Food Facts

Capturas tomadas con la aplicación corriendo en local, contra la API pública de Open Food Facts. Las imágenes están en [`docs/evidencia/`](docs/evidencia/).

### Búsqueda por código de barras (RF-05, RF-07)
Buscar productos → un código de 8 a 14 dígitos → detalle del producto.

![Detalle de un producto buscado por código](docs/evidencia/busqueda-codigo.png)

### Búsqueda por texto (RF-06)
Buscar productos → un nombre, marca o categoría → lista paginada de resultados.

![Resultados de una búsqueda por texto](docs/evidencia/busqueda-texto.png)

### Log de las llamadas
Cada llamada queda en el log del Host (`src/SmartPantry.HttpApi.Host/Logs/logs.txt` y la consola) con el formato `Open Food Facts - {Call}: {Result} ({ElapsedMilliseconds} ms)`. Para las búsquedas por código se registra el código de barras (es un dato público del producto); para las búsquedas por texto sólo se registra la página, nunca el texto buscado. La respuesta del proveedor no se registra.

![Líneas "Open Food Facts - ..." en el log del Host](docs/evidencia/log-open-food-facts.png)

### Métricas para el administrador (HU-05)
Administración → Métricas de integración.

![Pantalla de métricas de integración](docs/evidencia/metricas.png)

### Registro en la base
Filas de `AppExternalApiCalls`: tipo, resultado, código HTTP, duración y fecha, sin datos del usuario ni de la búsqueda (regla 5).

```sql
SELECT TOP 10 CreationTime, Type, Result, HttpStatusCode, DurationMs
FROM AppExternalApiCalls
ORDER BY CreationTime DESC;
```

![Filas de AppExternalApiCalls en SSMS](docs/evidencia/app-external-api-calls.png)

`Type` y `Result` se guardan como números: `Type` 0 = código de barras, 1 = búsqueda por texto; `Result` 0 = correcta, 1 = no encontrado, 2 = límite de solicitudes (429), 3 = error HTTP, 4 = tiempo agotado, 5 = sin conexión, 6 = respuesta no interpretable.

## 🧪 Pruebas y CI

**Comandos (los mismos que corre la CI):**

| Parte | Comando | Resultado |
|---|---|---|
| Backend: restaurar | `dotnet restore ./SmartPantry.slnx` | |
| Backend: compilar | `dotnet build ./SmartPantry.slnx --configuration Release --no-restore` | Sin errores |
| Backend: probar | `dotnet test ./SmartPantry.slnx --configuration Release --no-build` | **268 pruebas en verde**: Domain 90, Application 96, EF Core 82 |
| Angular: compilar | `yarn build` (en `angular/`) | Build de producción OK |
| Angular: probar | `yarn test --watch=false --browsers=ChromeHeadless` | **79 pruebas en verde** |

**Qué cubre cada proyecto**
- `SmartPantry.Domain.Tests`: reglas puras del dominio (vencimientos, calendario de Argentina, preferencias, notas, foto de perfil, métricas), sin base de datos.
- `SmartPantry.Application.Tests`: **pruebas unitarias** de los AppServices y Domain Services, sin base de datos. La consulta a Open Food Facts usa el cliente reemplazado por un mock (NSubstitute) y el resto usa `InMemoryRepository`, un repositorio en memoria. **Ninguna prueba depende de Internet.**
- `SmartPantry.EntityFrameworkCore.Tests`: **pruebas de integración**: AppServices y repositorios contra una base SQLite en memoria: propiedad de los datos, aislamiento entre usuarios, índices únicos y métricas. `Security/Authorization_Tests` usa la **autorización real de ABP** (el resto usa `AlwaysAllowAuthorization`) para comprobar el rechazo del acceso anónimo (401), el de un usuario común a las métricas (403) y el acceso del rol admin.
- Angular: cada pantalla tiene su spec (Jasmine + Karma), con los proxies reemplazados por mocks.

**Las mismas pruebas, como unitarias y como integración.** Las pruebas de los AppServices están escritas una sola vez, como clases abstractas en `Application.Tests` (el patrón de `SampleAppServiceTests` de la plantilla de ABP), y corren dos veces:
- `InMemory*_Tests` (en `Application.Tests`): con `SmartPantryApplicationUnitTestModule` y repositorios en memoria. Prueban las reglas y los casos de uso sin base de datos.
- `EfCore*_Tests` (en `EntityFrameworkCore.Tests`): con EF Core y SQLite. Comprueban además que el mapeo, las consultas y las restricciones de la base funcionan.
- Lo que sólo puede probar la base, como el rechazo de una advertencia duplicada por el índice único, queda únicamente en `EfCore*_Tests`.

### 📈 Cobertura de las pruebas unitarias

La Guía de Continuidad pide al menos **70 % de cobertura de líneas** del código propio de Domain y Application con las pruebas unitarias. Resultado actual: **96,2 %** (1.332 de 1.385 líneas).

`CodeCoverage.runsettings` (en la raíz) incluye sólo `SmartPantry.Domain` y `SmartPantry.Application` y excluye DTOs, migraciones, código generado y clases de configuración o arranque. Para medir:

```bash
dotnet test test/SmartPantry.Domain.Tests/SmartPantry.Domain.Tests.csproj --settings CodeCoverage.runsettings --collect:"Code Coverage;Format=Cobertura"
dotnet test test/SmartPantry.Application.Tests/SmartPantry.Application.Tests.csproj --settings CodeCoverage.runsettings --collect:"Code Coverage;Format=Cobertura"
```

Cada comando deja un `TestResults/<id>/*.cobertura.xml`. El total se calcula consolidando los dos informes, sin promediar: por cada archivo se cuenta una línea como cubierta si la ejecuta alguna de las dos corridas, y la cobertura es `100 × líneas cubiertas / líneas válidas`.

**CI (`.github/workflows/ci.yml`):** corre en cada push a `main` y `feature/*`, y en cada PR a `main`, `stg` y `prod` (el PR final de la entrega va a `prod`). Tiene dos trabajos en paralelo: `build-backend` (.NET 10: compilar y probar) y `build-frontend` (Node 24: instalar, compilar y probar Angular). Los background workers están desactivados en las pruebas, así que la CI no espera a la tarea periódica.
