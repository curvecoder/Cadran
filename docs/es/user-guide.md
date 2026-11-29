# Cadran - Guía del Usuario y Operaciones en Producción

<p align="center">
  <strong>Idiomas:</strong>
  <a href="../user-guide.md">English</a> |
  <a href="../fr/user-guide.md">Français</a> |
  <strong>Español</strong> |
  <a href="../de/user-guide.md">Deutsch</a>
</p>

Bienvenido al manual oficial de usuario de **Cadran**, una plataforma moderna de gestión de finanzas personales, control presupuestario y administración de patrimonio que prioriza la privacidad y el funcionamiento local.

Esta guía se organiza según el marco documental **Diátaxis**:
- 🎓 **[1. Tutorial de Inicio Rápido](#1-tutorial-de-inicio-r%C3%A1pido)** *(Aprendizaje)*: Paso a paso para configurar su espacio, importar su primer extracto y evaluar su salud financiera en 10 minutos.
- 🛠️ **[2. Guías Prácticas y Procedimientos](#2-gu%C3%ADas-pr%C3%A1cticas-y-procedimientos)** *(Orientado a tareas)*: Instrucciones para operaciones cotidianas (creación de perfiles CSV, desglose de tickets, reglas de automatización, copias cifradas).
- 🚀 **[3. Despliegue y Operaciones de Producción](#3-despliegue-y-operaciones-de-producci%C3%B3n)** *(Operativo)*: Uso del supervisor Windows Tray, ejecución como servicio de Windows con NSSM, archivo para Linux con unidad systemd segura, actualización de una instalación en Windows y Linux, y entornos aislados (air-gapped).
- 💡 **[4. Conceptos Clave y Lógica Financiera](#4-conceptos-clave-y-l%C3%B3gica-financiera)** *(Comprensión)*: Principios contables, Fecha Real vs. Fecha de Imputación Presupuestaria, cálculo del Margen Disponible y modelo de seguridad en dos niveles.
- 📖 **[5. Referencia Funcional](#5-referencia-funcional)** *(Informativo)*: Sintaxis de comodines, formatos de importación y navegación mediante teclado.

---

## 1. Tutorial de Inicio Rápido

### 1.1. Iniciar la Aplicación
1. **Ejecutar el binario**:
   - En Windows: Haga doble clic en `Cadran.Launcher.exe` (o ejecute `dotnet run --project Ledger/Ledger.csproj`).
   - En Linux: Ejecute `./Cadran` o inicie el demonio systemd `cadran.service`.
2. **Acceder a la Interfaz Web**: Abra su navegador y visite `http://localhost:5000`.
3. **Seleccionar Idioma**: Haga clic en el selector de idioma (`EN` / `FR`) en la barra de navegación superior.
4. **Registrar su Cuenta**:
   - Haga clic en **Crear una cuenta**.
   - Introduzca su nombre completo, dirección de correo electrónico y una contraseña segura (mínimo 8 caracteres, combinando letras y números).
   - Al registrarse, Cadran inicializa automáticamente un catálogo predeterminado completo de categorías de ingresos y gastos.

### 1.2. Crear su Primera Cuenta Bancaria
1. En la barra de navegación, acceda a **Cuentas** (`/Accounts`).
2. Haga clic en **Nueva Cuenta**.
3. Indique la entidad financiera (ej. `Santander`, `BBVA`, `CaixaBank`, `Chase`).
4. Asigne el **Nombre de la cuenta** (ej. `Cuenta Corriente Principal`).
5. Seleccione el **Tipo de cuenta** (Corriente, Ahorro, Inversión, Tarjeta de Crédito) y la **Divisa** (ej. `EUR`, `USD`, `GBP`, `MXN`).
6. Introduzca su **Saldo Inicial** previo al primer extracto que vaya a importar y haga clic en **Guardar**.

### 1.3. Importar su Primer Extracto
1. Vaya a **Importaciones** (`/Import`).
2. Seleccione la cuenta de destino en la lista desplegable.
3. Elija el formato de archivo:
   - **OFX / QFX**: Formato bancario nativo con validación automática del número de cuenta `<ACCTID>`.
   - **CSV**: Formato de texto delimitado configurable con perfiles de mapeo.
4. Arrastre y suelte su archivo bancario.
5. Revise la vista previa de las transacciones y haga clic en **Confirmar Importación**. Cadran descartará automáticamente los posibles duplicados.

---

## 2. Guías Prácticas y Procedimientos

### 2.1. Desglosar una Transacción en Varias Categorías
Cuando un único recibo o ticket incluye compras pertenecientes a diferentes partidas presupuestarias (ej. alimentación y material de oficina):
1. Vaya a **Transacciones** (`/Transactions`).
2. Haga clic en la fila de la transacción para abrir el panel lateral de edición.
3. Haga clic en **Desglosar Transacción**.
4. Defina el importe de cada línea, su categoría y un sub-beneficiario opcional.
5. La suma de todas las líneas del desglose debe coincidir con el importe total original.
6. Haga clic en **Guardar Desglose**.

### 2.2. Automatizar la Categorización con el Motor de Reglas
1. Acceda a **Configuración > Reglas de Automatización** (`/Rules`).
2. Haga clic en **Nueva Regla**.
3. Defina los criterios:
   - **Patrón de Descripción**: Use comodines (`*AMZN*`, `NETFLIX%`) o expresiones regulares (`^UBER\s*EATS`).
   - **Filtro de Cuenta**: Limite la regla a una cuenta específica o aplíquela globalmente.
   - **Rango de Importes**: Límites mínimo y máximo opcionales.
4. Defina la acción objetivo:
   - Asignar categoría y subcategoría.
   - Asignar beneficiario / comercio normalizado.
   - Opcional: Activar **Mover al Mes Presupuestario Siguiente** (+1 mes de compensación).
5. Marque **Aplicar retroactivamente a transacciones existentes** para reclasificar su historial.
6. Haga clic en **Guardar Regla**.

### 2.3. Gestionar Gastos Periódicos y Margen Disponible
1. Acceda a **Gastos Periódicos** (`/Recurring`).
2. Revise las suscripciones y facturas fijas detectadas automáticamente (gimnasio, streaming, alquiler, suministros).
3. Confirme o ajuste la periodicidad (Mensual, Trimestral, Anual) y el día de cobro previsto.
4. La métrica **Margen Disponible** (*Safe-to-Spend*) descuenta de forma dinámica los compromisos periódicos pendientes de su saldo actual a medida que avanza el mes.

### 2.4. Leer los informes: paneles y tabla dinámica (TCD)
Abra **Informes y Gráficos** (`/Reports`). La página tiene dos pestañas, **Paneles** y **Tabla Dinámica (TCD)**.

**Paneles**
1. Haga clic en **Añadir widget** para colocar una tarjeta KPI, un gráfico o una lista en el panel actual. Para cambiar un widget existente, abra su menú y elija **Modificar**: se abre la misma ventana con su título, tipo, período, ancho, categorías, cuentas y número de elementos del top, y **Guardar** aplica los cambios. Si se rechaza un valor, la ventana permanece abierta con la lista de errores.
2. El selector **Cuentas**, en la parte superior del panel, elige las cuentas analizadas. **Aplicar** usa la selección solo para la vista actual (el selector muestra entonces **Selección no guardada**); **Guardar como predeterminado** la guarda para este panel. Mientras no haya una selección guardada, solo se analizan las cuentas corrientes activas; no marcar ninguna cuenta significa todas las cuentas.
3. Un widget puede tener sus propias **Cuentas del widget**, que prevalecen sobre la selección del panel.
4. Arrastre un widget por el asa situada a la izquierda de su título para cambiar su posición en la cuadrícula; el gesto también funciona con el dedo en una pantalla táctil. Con el teclado, abra el menú del widget y use **Subir** o **Bajar**. El nuevo orden se guarda al instante, sin recargar la página; si falla el guardado, aparece un mensaje de error y se recupera el orden anterior.
5. **Saldo neto** = ingresos menos gastos. **Ahorro** suma las operaciones de las categorías marcadas como ahorro (un cargo es una aportación, un abono una retirada) en todas las cuentas, sea cual sea la selección del panel.

**Marcar una categoría como ahorro**
En **Categorías**, edite una categoría o subcategoría y active **Ahorro (tarjeta Ahorro de los informes)**. Categorice solo un lado de una transferencia interna; si no, ambos lados se anulan.

**Tabla Dinámica (TCD)**
1. Elija las dimensiones **Filas (Eje vertical)** y **Columnas (Eje horizontal)** (categorías, comercios, cuentas, periodos), el **Tipo de flujo** y la **Métrica**: **Suma**, **Promedio por operación** o **Número de operaciones**.
2. Restrinja las cuentas analizadas con **Filtrar cuentas**; sin filtro ni vista predeterminada guardada, se aplica la selección del panel predeterminado.
3. Con la métrica **Suma**, el pie muestra **Total ingresos**, **Total gastos** (sin el ahorro), **Ahorro** (si lo hay) y el **Saldo** con signo = ingresos - gastos - ahorro, por columna, en total y como media mensual. Cada porcentaje se calcula sobre el total de su sentido.
4. Con la métrica **Promedio por operación**, el pie muestra el importe medio de un ingreso, de un gasto y de una operación de ahorro, sin saldo.
5. Haga clic en una celda para ver las operaciones que la componen, y use **Exportar a CSV** en cualquier momento.

---

### 2.5. Introducir una operación a mano y conciliarla con el extracto

El botón **Nueva operación** del registro de operaciones añade una operación antes de que llegue el extracto. Las entradas manuales llevan la etiqueta «Entrada manual» y se aíslan con el filtro **Origen**. Tras importar el extracto, abrir **Conciliar entradas manuales** (o seguir el enlace del resultado de la importación): cada par propuesto comparte cuenta, tipo e importe, con fechas dentro de la tolerancia de duplicados. **Fusionar** conserva la operación importada, completa sus campos vacíos (categoría, comercio, fecha presupuestaria, estado, notas, desglose) con los de la entrada y elimina esta última.

## 3. Despliegue y Operaciones de Producción

### 3.1. Supervisor Windows Tray (`Cadran.Launcher.exe`)
Para puestos de escritorio Windows, `Cadran.Launcher.exe` ofrece una integración silenciosa:
- Permanece en el área de notificaciones (junto al reloj del sistema).
- Inicia automáticamente el servidor Kestrel y abre su navegador predeterminado.
- Realiza copias de seguridad de la base de datos con marca temporal al iniciar y al cerrar.
- Incluye un menú contextual con opciones directas para **Ver registros** y **Reiniciar servidor**.

### 3.2. Ejecución como Servicio Seguro de Windows (NSSM)
Para ejecutar Cadran como servicio permanente en segundo plano sin necesidad de mantener abierta una sesión interactiva:

1. **Instalar NSSM**:
   ```powershell
   # Vía winget
   winget install NSSM.NSSM

   # Vía Chocolatey
   choco install nssm

   # Vía Scoop
   scoop install nssm
   ```

2. **Configurar e Instalar el Servicio**:
   ```powershell
   # Definir rutas
   $serviceName = "Cadran"
   $binaryPath = "C:\Cadran\app\Cadran.exe"
   $appDir = "C:\Cadran\app"

   # Instalar servicio
   nssm install $serviceName $binaryPath
   nssm set $serviceName AppDirectory $appDir
   nssm set $serviceName AppParameters "--urls http://0.0.0.0:5000"
   nssm set $serviceName Start SERVICE_AUTO_START

   # Variables de entorno
   nssm set $serviceName AppEnvironmentExtra "ASPNETCORE_ENVIRONMENT=Production" "Server__AllowNetworkAccess=true"

   # Iniciar servicio
   nssm start $serviceName
   ```

3. **Verificar Estado**:
   ```powershell
   Get-Service -Name Cadran
   ```

### 3.3. Ejecución en Linux en producción

Cadran se distribuye para Linux x64 como un único archivo, `Cadran-*-linux-x64.tar.gz`. Es autónomo (self-contained): incluye el runtime .NET 9 y el motor SQLCipher, por lo que no hay que instalar ningún runtime en el sistema. El archivo contiene el ejecutable `Cadran`, los directorios vacíos `data/` y `backups/`, `README.md` y `LICENSE`.

#### Prueba rápida desde el archivo

```bash
mkdir cadran && tar -xzf Cadran-1.4.0-linux-x64.tar.gz -C cadran
cd cadran && ./Cadran --urls http://0.0.0.0:5000
```

En el primer inicio, Cadran crea e inicializa `data/cadran.db`.

#### Instalación como servicio `systemd`

Úselo para ejecutar Cadran como servicio permanente en segundo plano en un servidor doméstico, un VPS o una máquina dedicada, iniciado en el arranque y supervisado por `systemd`.

1. **Crear usuario y directorio dedicados sin privilegios**:
   ```bash
   sudo useradd --system --shell /usr/sbin/nologin --home-dir /opt/cadran cadran
   sudo mkdir -p /opt/cadran
   ```

2. **Descomprimir archivo de distribución y configurar permisos**:
   ```bash
   sudo tar -xzf Cadran-1.0.0-linux-x64.tar.gz -C /opt/cadran
   sudo chown -R cadran:cadran /opt/cadran
   sudo chmod +x /opt/cadran/Cadran
   ```

3. **Desplegar la unidad de servicio systemd protegida (`/etc/systemd/system/cadran.service`)**:
   ```ini
   [Unit]
   Description=Cadran Personal Finance Web Application
   After=network.target

   [Service]
   Type=simple
   User=cadran
   Group=cadran
   WorkingDirectory=/opt/cadran
   ExecStart=/opt/cadran/Cadran --urls http://127.0.0.1:5000
   Restart=always
   RestartSec=10

   # Protección de seguridad
   NoNewPrivileges=true
   ProtectSystem=full
   ProtectHome=true
   PrivateTmp=true
   ProtectControlGroups=true

   # Entorno
   Environment=ASPNETCORE_ENVIRONMENT=Production
   Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
   Environment=XDG_DATA_HOME=/opt/cadran/data

   [Install]
   WantedBy=multi-user.target
   ```

4. **Habilitar e iniciar el servicio**:
   ```bash
   sudo systemctl daemon-reload
   sudo systemctl enable --now cadran.service
   sudo systemctl status cadran.service
   ```

5. **Consultar registros de la aplicación**:
   ```bash
   journalctl -u cadran.service -f
   ```

### 3.4. Actualizar Cadran

Una actualización sustituye los archivos del programa y conserva sus datos. En el siguiente arranque, Cadran aplica automáticamente los cambios del esquema de la base de datos; no hay ninguna migración manual.

**Qué debe conservar una actualización**

| Elemento | Windows (archivo) | Linux (servicio `systemd`) |
| :--- | :--- | :--- |
| Base de datos | `app\data\cadran.db` (con los archivos `-wal` y `-shm`) | `/opt/cadran/data/cadran.db` |
| Copias de seguridad | `app\backups\` | `/opt/cadran/backups/` |
| Clave de la base guardada | `%LOCALAPPDATA%\Cadran\dbkey.dat`, fuera de la carpeta de instalación | `/opt/cadran/data/Cadran/dbkey.dat` (`XDG_DATA_HOME=/opt/cadran/data`) |
| Ajustes del lanzador | `launcher.json`, junto a `Cadran.Launcher.exe` | — |
| Instantáneas del script de actualización | `update-backups\` | `/opt/cadran/update-backups/` |

Ningún archivo de distribución contiene base de datos, clave ni `launcher.json`, por lo que extraer una nueva versión sobre una instalación existente no los sobrescribe. En cambio, cualquier modificación de `appsettings.json` se sobrescribe: defina esas opciones como variables de entorno (`AppEnvironmentExtra` de NSSM, líneas `Environment=` de la unidad `systemd`).

#### Usar el script de actualización

Los archivos publicados después de la 1.4.0 incluyen un script de actualización junto al programa, `update-cadran.ps1` en Windows y `update-cadran.sh` en Linux; ambos se adjuntan también a cada release. El script:
1. lee la versión instalada en el archivo `VERSION` (una instalación 1.4.0 o anterior no lo tiene y siempre se actualiza);
2. busca la última release en GitHub, o la indicada con `-Version` / `--version`, y se detiene si la instalación ya tiene esa versión;
3. descarga el archivo y `SHA256SUMS.txt`, y se detiene si la huella no coincide;
4. detiene Cadran: el servicio NSSM, o el lanzador y el servidor, en Windows; el servicio `systemd`, o el proceso iniciado desde la carpeta, en Linux;
5. guarda la instalación, sin su carpeta `backups`, en `update-backups/` (se conservan las tres últimas);
6. extrae la nueva versión sobre la instalación y escribe `VERSION`. Si este paso falla, el script restaura la instalación guardada, vuelve a iniciar lo que estaba en marcha y se detiene con un error;
7. vuelve a iniciar lo que estaba en marcha y espera a que el servidor responda. Si no responde en 90 segundos, el script restaura la instalación guardada y la vuelve a iniciar.

El script es la única parte de Cadran que se conecta a Internet, y solo cuando usted lo ejecuta.

**Windows**
```powershell
cd C:\Cadran
.\update-cadran.ps1 -CheckOnly
.\update-cadran.ps1
```
- Si existe un servicio llamado `Cadran`, el script actualiza el servicio; si no, cierra el lanzador y el servidor y vuelve a iniciar el lanzador si estaba en marcha. Cerrado así, el lanzador no hace su copia al salir: la instantánea de `update-backups\` la sustituye.
- Ejecútelo desde un PowerShell de administrador cuando Cadran funcione como servicio. Si la ejecución de scripts está desactivada, ejecute `powershell -ExecutionPolicy Bypass -File .\update-cadran.ps1`.
- Opciones: `-InstallDir` (por defecto: la carpeta del script), `-Version`, `-Force` (reinstalar la misma versión), `-ServiceName`, `-Url` (por defecto: `http://localhost:<Port de launcher.json>`).

**Linux**
```bash
sudo bash /opt/cadran/update-cadran.sh --check
sudo bash /opt/cadran/update-cadran.sh
```
- Si existe `cadran.service` y su `WorkingDirectory` es la carpeta de instalación, el script detiene y vuelve a iniciar el servicio y lee la dirección del servidor en el `--urls` de la unidad. Si no, detiene el proceso iniciado desde la carpeta y muestra el comando para volver a iniciarlo.
- Opciones: `--dir` (por defecto: la carpeta del script), `--version`, `--force`, `--service`, `--url`. `curl` debe estar instalado.
- Una actualización desde la 1.5.0 detenida en `Cannot change ownership to uid 197609` dejó el servicio detenido: el archivo 1.5.0 registraba los propietarios de Windows. Vuelva a ejecutar el script: los archivos a partir de la 1.5.1 ya no los incluyen, y el script ahora restaura la instalación anterior si la extracción falla.

**Primera actualización desde la 1.4.0 o anterior**: esos archivos aún no incluyen el script. Descárguelo una vez en la carpeta de instalación:
```powershell
Invoke-WebRequest https://raw.githubusercontent.com/curvecoder/Cadran/main/scripts/update-cadran.ps1 -OutFile C:\Cadran\update-cadran.ps1 -UseBasicParsing
```
```bash
sudo curl -fsSL -o /opt/cadran/update-cadran.sh https://raw.githubusercontent.com/curvecoder/Cadran/main/scripts/update-cadran.sh
```

Para actualizar sin el script, siga los pasos siguientes.

#### Antes de cualquier actualización

1. Descargue el nuevo archivo y `SHA256SUMS.txt` desde la página de la release y compruebe el archivo:
   ```powershell
   (Get-FileHash .\Cadran-1.5.0-win-x64.zip -Algorithm SHA256).Hash.ToLower()
   ```
   ```bash
   sha256sum -c --ignore-missing SHA256SUMS.txt
   ```
   La huella debe coincidir con la línea de ese archivo en `SHA256SUMS.txt`.
2. Lea las notas de la versión por si incluyen un paso propio de esa versión.

#### Windows con el supervisor de bandeja

1. Haga clic derecho en el icono de Cadran del área de notificación y elija **🚪 Salir de Cadran**. El lanzador detiene el servidor y, si las copias automáticas están activadas, hace una copia al salir.
2. Copie la carpeta `app\data` fuera de la carpeta de instalación como copia de seguridad adicional.
3. Extraiga el nuevo archivo sobre la carpeta de instalación, sustituyendo los archivos existentes:
   ```powershell
   Expand-Archive -Path .\Cadran-1.5.0-win-x64.zip -DestinationPath C:\Cadran -Force
   ```
4. Inicie `Cadran.Launcher.exe`. Con las copias automáticas activadas, hace una copia al iniciarse y después arranca el nuevo servidor.

Realice la actualización con la misma cuenta de Windows que antes: la clave guardada está protegida por DPAPI para esa cuenta. Con otra cuenta, Cadran pide la frase de contraseña de la base.

#### Servicio de Windows (NSSM)

```powershell
nssm stop Cadran
Copy-Item C:\Cadran\app\data "C:\Cadran-backup-$(Get-Date -Format yyyyMMdd)" -Recurse
Expand-Archive -Path .\Cadran-1.5.0-win-x64.zip -DestinationPath $env:TEMP\cadran-update -Force
Copy-Item "$env:TEMP\cadran-update\app\*" C:\Cadran\app -Recurse -Force
nssm start Cadran
Get-Service -Name Cadran
```

Solo se necesita la carpeta `app` del archivo: el servicio ejecuta `Cadran.exe` directamente, sin el lanzador.

#### Linux (servicio `systemd`)

```bash
sudo systemctl stop cadran.service
sudo tar -czf /var/backups/cadran-data-$(date +%Y%m%d).tar.gz -C /opt/cadran data backups
sudo tar -xzf Cadran-1.5.0-linux-x64.tar.gz -C /opt/cadran
sudo chown -R cadran:cadran /opt/cadran
sudo chmod +x /opt/cadran/Cadran
sudo systemctl start cadran.service
journalctl -u cadran.service -n 50
```

Las carpetas `data/` y `backups/` del archivo están vacías, así que extraerlo sobre `/opt/cadran` deja en su sitio la base y las copias existentes. La unidad `systemd` no cambia.

Para una instalación ejecutada desde una carpeta extraída (prueba rápida), detenga `./Cadran`, extraiga el nuevo archivo en la misma carpeta y vuelva a iniciarlo. La clave guardada está en `~/.local/share/Cadran/dbkey.dat` (o `$XDG_DATA_HOME/Cadran/dbkey.dat`) y no se ve afectada.

#### Volver a la versión anterior

Una base abierta por una versión más reciente puede contener cambios de esquema que la versión anterior no conoce. Para volver atrás:
1. Detenga Cadran (área de notificación, `nssm stop Cadran` o `systemctl stop`).
2. Extraiga el archivo anterior de la misma forma.
3. Restaure la copia de la carpeta de datos hecha antes de la actualización, o la instantánea del script de actualización en `update-backups/`, que contiene la instalación anterior con su base (una carpeta en Windows, un archivo `.tar.gz` en Linux). En Windows, el lanzador también puede restaurar una copia desde su pestaña **Copias y Restauración** con **🔄 Restaurar selección**, con el servidor detenido.

### 3.5. Entornos Aislados sin Conexión (Air-Gapped)
Cadran es 100 % autónomo:
- Todos los estilos, iconos y tipografías (Inter, Bootstrap Icons) están embebidos localmente en `wwwroot`.
- No realiza peticiones a CDNs ni a servidores de recursos externos.
- Opera con total fiabilidad en puestos de trabajo desconectados de internet o redes cerradas.

---

## 4. Conceptos Clave y Lógica Financiera

### 4.1. Fecha Real vs. Fecha de Imputación Presupuestaria
Un conflicto presupuestario común ocurre cuando los ingresos de nómina recibidos a final de mes (ej. cobrados el 28 de abril) distorsionan el flujo de caja de abril en lugar de financiar los costes de mayo.
- **Fecha Real**: Fecha bancaria efectiva del movimiento (utilizada para conciliar extractos).
- **Fecha de Imputación Presupuestaria**: Período contable que la transacción financia realmente. Las reglas pueden desplazar automáticamente ingresos a `+1 mes` para preservar comparativas presupuestarias fieles.

### 4.2. Cálculo del Margen Disponible (Safe-to-Spend)
$$\text{Margen Disponible} = \text{Saldo Actual en Cuenta} - \sum \text{Compromisos Periódicos Pendientes hasta el Próximo Ingreso}$$

En vez de esperar a que se carguen las facturas programadas, Cadran reserva fondos para los débitos esperados desde el primer día del ciclo mensual.

### 4.3. Modelo de Seguridad y Acceso Remoto (VPN vs. 2FA TOTP No Probada)
Cadran opera mediante un modelo de defensa en dos niveles (aislamiento por cuenta de usuario y cifrado opcional en reposo de la base SQLite con SQLCipher).

> [!WARNING]
> **Aviso de Seguridad Crítico sobre Acceso Remoto y 2FA TOTP**:
> La autenticación de dos factores TOTP con contraseñas de un solo uso fue incorporada inicialmente con claves de recuperación sin conexión. No obstante, **esta funcionalidad no ha sido probada y será descontinuada y eliminada en una versión futura**.
> Se desaconseja terminantemente exponer Cadran directamente a internet. Cadran está estrictamente concebida como una aplicación de ámbito local. Si necesita acceder a su instancia de forma remota fuera de su red doméstica, **no debe** abrir puertos web directamente a internet; utilice en su lugar un túnel VPN privado y seguro como **WireGuard** o Tailscale.

---

## 5. Referencia Funcional

### 5.1. Sintaxis de Coincidencias en Reglas
| Patrón | Sintaxis | Ejemplo | Coincide con |
|---|---|---|---|
| **Exacto** | Texto plano | `NETFLIX` | Etiqueta exacta `NETFLIX` |
| **Comodín prefijo/sufijo** | `*` o `%` | `*AMAZON*` | Cualquier transacción que contenga `AMAZON` |
| **Carácter único** | `?` | `TAXI ?` | `TAXI 1`, `TAXI A` |
| **Expresión regular** | `^regex$` | `^(UBER\|BOLT)\s*VIAJE` | Descripciones que comiencen por `UBER VIAJE` o `BOLT VIAJE` |

### 5.2. Formatos de Importación Compatibles
- **OFX 1.x / 2.x & QFX**: Compatibilidad integral con las etiquetas `<STMTTRN>`, `<FITID>`, `<TRNAMT>`, `<NAME>`, `<MEMO>`.
- **CSV**: Perfiles de mapeo flexibles compatibles con delimitadores personalizados (`;`, `,`, `\t`), formatos de fecha (`dd/MM/yyyy`, `yyyy-MM-dd`, `MM/dd/yyyy`) y notaciones decimales (`.` o `,`).
