# Bug 741 — Aislamiento de caché SQL, CORS y TLS SMTP

[Work item 741](https://dev.azure.com/ElRoso/Commons/_workitems/edit/741)

## Alcance y evidencia

Solo Backend y documentación de integración afectada. La clave de caché es el nombre del tipo y GetAsync lee aun con DbCacheIsEnabled desactivado. Los filtros globales de EF pueden variar según el ámbito del consumidor. CORS admite cualquier origen si falta la lista, incluso fuera de desarrollo. SMTP configura EnableSsl desde un booleano cuyo valor predeterminado es false.

## Plan TDD

1. RED con dos ámbitos de acceso y la misma entidad, caché desactivada y claves de tipos homónimos. GREEN separar las entradas por tipo completo y ámbito de acceso explícito, impedir reutilización sin ámbito seguro y omitir lecturas y escrituras cuando está desactivada. Conservar invalidación coherente y probarla.
2. RED con CORS sin configuración fuera de desarrollo y con orígenes explícitos. GREEN denegar orígenes no configurados fuera de desarrollo, conservando los configurados. Revisar la extensión obsoleta y las pruebas existentes para evitar un bypass.
3. RED con SMTP sin configuración TLS y credenciales con TLS deshabilitado. GREEN exigir TLS por defecto y rechazar combinaciones inseguras salvo excepción explícita de desarrollo. Verificar que SMTP autenticado no envíe credenciales sin protección en producción.
4. REFACTOR con pruebas verdes. Actualizar README y manuales afectados con configuración y migración. Ejecutar pruebas .NET en serie, compilación Release y controles de formato disponibles.

## Riesgos y criterios

Los consumidores con caché global deberán declarar un ámbito seguro para conservar el beneficio. Las aplicaciones sin orígenes CORS o sin TLS configurado pueden necesitar cambios de configuración. Verificar aislamiento, invalidación, comportamiento sin configuración, orígenes permitidos y rechazo de SMTP inseguro mediante pruebas automatizadas. No modificar Frontend.

## Ejecución

- RED: caché, CORS, SMTP e invalidación entre ámbitos reprodujeron fallos.
- GREEN: 58 pruebas filtradas aprobadas con `dotnet test Tests/ElRoso.Commons.Tests.csproj --no-restore -m:1 --filter 'FullyQualifiedName~ElRosoRepositoryBaseTests|FullyQualifiedName~ConfigureServicesTests|FullyQualifiedName~SmtpMailServiceTests'`.
- Caché optativa por ámbito explícito e invalidación entre ámbitos tras guardar; CORS cerrado sin lista fuera de Development.
- SMTP requiere TLS salvo excepción explícita sin credenciales en Development. Pendientes documentación y validación completa.
