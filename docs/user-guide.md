# Cadran - User Guide & Production Operations

<p align="center">
  <strong>Languages:</strong>
  <strong>English</strong> |
  <a href="fr/user-guide.md">Français</a> |
  <a href="es/user-guide.md">Español</a> |
  <a href="de/user-guide.md">Deutsch</a>
</p>

Welcome to the official user manual for **Cadran**, a modern, privacy-first personal finance, budget tracking, and wealth management platform.

This guide is structured according to the **Diátaxis** framework:
- 🎓 **[1. Getting Started Tutorial](#1-getting-started-tutorial)** *(Learning-oriented)*: A step-by-step walkthrough to configure your workspace, import your first statement, and inspect your financial health in 10 minutes.
- 🛠️ **[2. How-To Practical Guides](#2-how-to-practical-guides)** *(Task-oriented)*: Step-by-step recipes for day-to-day operations (CSV profile creation, receipt splitting, automation rules, encrypted backups).
- 🚀 **[3. Deployment & Production Operations](#3-deployment--production-operations)** *(Operational)*: Running the Windows Tray Supervisor, installing as a Windows Service with NSSM, deploying the Linux archive with a systemd unit, updating an installation on Windows and Linux, and air-gapped environments.
- 💡 **[4. Key Concepts & Financial Rationale](#4-key-concepts--financial-rationale)** *(Understanding-oriented)*: Accounting principles, Real Date vs. Budget Imputation Date, Safe-to-Spend calculation, and the two-tier security model.
- 📖 **[5. Functional Reference](#5-functional-reference)** *(Information-oriented)*: Wildcard syntax, CSV import formats, and keyboard navigation.

---

## 1. Getting Started Tutorial

### 1.1. Starting the Application
1. **Launch the binary**:
   - On Windows: Double-click `Cadran.Launcher.exe` (or run `dotnet run --project Ledger/Ledger.csproj`).
   - On Linux: Execute `./Cadran` or start the `cadran.service` systemd daemon.
2. **Access the Web Interface**: Open your browser and navigate to `http://localhost:5000`.
3. **Select Language**: Click the language toggle (`EN` / `FR`) in the navigation bar.
4. **Register Your Account**:
   - Click **Create an Account**.
   - Enter your full name, email address, and a secure password (minimum 8 characters, with letters and numbers).
   - Upon creation, Cadran initializes a comprehensive default catalog of income and expense categories.

### 1.2. Creating Your First Account
1. From the navigation bar, go to **Accounts** (`/Accounts`).
2. Click **New Account**.
3. Specify your financial institution (e.g., `Chase`, `Barclays`, `BNP Paribas`, `BoursoBank`).
4. Set the **Account Name** (e.g., `Main Checking Account`).
5. Choose the **Account Type** (Checking, Savings, Investment, Credit Card) and **Currency** (e.g., `EUR`, `USD`, `GBP`).
6. Enter your **Initial Balance** prior to the first imported statement, then click **Save**.

### 1.3. Importing Your First Statement
1. Navigate to **Imports** (`/Import`).
2. Select your target account from the dropdown.
3. Choose your file format:
   - **OFX / QFX**: Native banking format with automatic `<ACCTID>` validation.
   - **CSV**: Configurable delimited text format.
4. Drag and drop your bank file.
5. Review the preview list and click **Confirm Import**. Cadran automatically screens for duplicates.

---

## 2. How-To Practical Guides

### 2.1. Splitting a Transaction Across Categories
When a single store receipt contains items that belong to different budget buckets (e.g., groceries and home office supplies):
1. Navigate to **Transactions** (`/Transactions`).
2. Click on the transaction row to open the editing drawer.
3. Click **Split Transaction**.
4. Specify each split amount, category, and optional sub-merchant.
5. The total of all split rows must match the original transaction amount.
6. Click **Save Splits**.

### 2.2. Automating Categorization with the Rules Engine
1. Go to **Settings > Automation Rules** (`/Rules`).
2. Click **New Rule**.
3. Define the criteria:
   - **Label Pattern**: Use wildcards (`*AMZN*`, `NETFLIX%`) or regular expressions (`^UBER\s*EATS`).
   - **Account Filter**: Restrict to a specific account or apply globally.
   - **Amount Range**: Optional minimum and maximum bounds.
4. Define the target action:
   - Assign Category and Subcategory.
   - Assign Payee / Merchant.
   - Optional: Toggle **Shift to Next Budget Month** (+1 month offset).
5. Check **Apply Retroactively to Existing Transactions** to reclassify past statements.
6. Click **Save Rule**.

### 2.3. Managing Recurring Charges & Safe-to-Spend
1. Navigate to **Recurring Charges** (`/Recurring`).
2. Review automatically detected subscriptions (gym memberships, streaming, rent, utilities).
3. Confirm or adjust payment frequency (Monthly, Quarterly, Annual) and expected due day.
4. The **Safe-to-Spend** metric dynamically deducts pending recurring obligations from your current balance as the month progresses.

### 2.4. Reading Reports: Dashboards and Pivot Table (TCD)
Open **Reports & Charts** (`/Reports`). The page has two tabs, **Dashboards** and **Pivot Table (TCD)**.

**Dashboards**
1. Click **Add widget** to place a KPI card, a chart or a list on the current dashboard. To change an existing widget, open its menu and choose **Edit**: the same window opens with the widget's title, type, period, width, categories, accounts and number of top items, and **Save** applies the changes. If a value is refused, the window stays open with the list of errors.
2. Use the **Accounts** selector at the top of the dashboard to choose the analysed accounts. **Apply** uses the selection for the current view only (the selector then shows **Unsaved selection**); **Save as default** stores it for this dashboard. Until a selection is saved, only active checking accounts are analysed; ticking no account means all accounts.
3. A widget can carry its own **Widget accounts**, which take precedence over the dashboard selection.
4. Drag a widget by the handle to the left of its title to change its position in the grid; it also works with a finger on a touch screen. From the keyboard, open the widget's menu and use **Move up** or **Move down**. The new order is saved at once, without reloading the page; if saving fails, an error message appears and the previous order comes back.
5. **Net balance** is income minus expenses. **Savings** sums the transactions of the categories marked as savings (a debit is a deposit, a credit a withdrawal) on all accounts, whatever the dashboard selection.

**Marking a category as savings**
In **Categories**, edit a category or subcategory and switch on **Savings (Savings card in reports)**. Categorize only one side of an internal transfer, otherwise both sides cancel out.

**Pivot Table (TCD)**
1. Choose the **Rows (Vertical axis)** and **Columns (Horizontal axis)** dimensions (categories, merchants, bank accounts, periods), the **Flow type** and the **Metric**: **Sum**, **Average per transaction** or **Transaction count**.
2. Narrow the analysed accounts with **Filter accounts**; without a filter or a saved default view, the selection of the default dashboard is applied.
3. With the **Sum** metric, the footer shows **Total income**, **Total expenses** (excluding savings), **Savings** (when there is any) and the signed **Balance** = income - expenses - savings, per column, in total and as a monthly average. Each share (%) is relative to the total of its own direction.
4. With the **Average per transaction** metric, the footer shows the average income, expense and savings transaction, without a balance.
5. Click any cell to inspect the underlying transactions, and use **Export to CSV** at any time.

---

### 2.5. Entering a Transaction by Hand and Matching It to the Statement

Use **New operation** in the transactions register to add a transaction before the statement arrives. Manual entries carry a "Manual entry" badge and can be isolated with the **Origin** filter. After importing the statement, open **Match manual entries** (or follow the link shown in the import result): each proposed pair shares account, type and amount, with dates within the duplicate tolerance. **Merge** keeps the imported transaction, fills its empty fields (category, merchant, budget date, status, notes, split) from the manual entry, then deletes the manual entry.

## 3. Deployment & Production Operations

### 3.1. Windows Tray Supervisor (`Cadran.Launcher.exe`)
For desktop Windows environments, `Cadran.Launcher.exe` provides a seamless tray application:
- Resides quietly in the Windows notification area (near the clock).
- Automatically starts the Kestrel server and opens your default browser.
- Executes automated timestamped database backups upon launch and exit.
- Provides a one-click **View Logs** and **Restart Server** context menu.

### 3.2. Running as a Hardened Windows Service (NSSM)
To run Cadran as a persistent background service without an interactive user login, use **NSSM** (Non-Sucking Service Manager):

1. **Install NSSM**:
   ```powershell
   # Via winget
   winget install NSSM.NSSM

   # Via Chocolatey
   choco install nssm

   # Via Scoop
   scoop install nssm
   ```

2. **Configure and Install the Service**:
   ```powershell
   # Define paths
   $serviceName = "Cadran"
   $binaryPath = "C:\Cadran\app\Cadran.exe"
   $appDir = "C:\Cadran\app"

   # Install service
   nssm install $serviceName $binaryPath
   nssm set $serviceName AppDirectory $appDir
   nssm set $serviceName AppParameters "--urls http://0.0.0.0:5000"
   nssm set $serviceName Start SERVICE_AUTO_START

   # Set environment variables
   nssm set $serviceName AppEnvironmentExtra "ASPNETCORE_ENVIRONMENT=Production" "Server__AllowNetworkAccess=true"

   # Start service
   nssm start $serviceName
   ```

3. **Verify Status**:
   ```powershell
   Get-Service -Name Cadran
   ```

### 3.3. Running on Linux: Production Deployments

Cadran ships for Linux x64 as a single archive, `Cadran-*-linux-x64.tar.gz`. It is self-contained: it bundles the .NET 9 runtime and the SQLCipher engine, so no runtime has to be installed on the host. The archive holds the `Cadran` executable, empty `data/` and `backups/` directories, `README.md` and `LICENSE`.

#### Quick Try from the Archive

```bash
mkdir cadran && tar -xzf Cadran-1.4.0-linux-x64.tar.gz -C cadran
cd cadran && ./Cadran --urls http://0.0.0.0:5000
```

On first launch, Cadran creates and initializes `data/cadran.db`.

#### Installing as a `systemd` Service

Use this to run Cadran as a permanent background service on a home server, VPS or dedicated machine, started at boot and supervised by `systemd`.

1. **Create a dedicated unprivileged service user and directory**:
   ```bash
   sudo useradd --system --shell /usr/sbin/nologin --home-dir /opt/cadran cadran
   sudo mkdir -p /opt/cadran
   ```

2. **Extract distribution archive and configure permissions**:
   ```bash
   sudo tar -xzf Cadran-1.0.0-linux-x64.tar.gz -C /opt/cadran
   sudo chown -R cadran:cadran /opt/cadran
   sudo chmod +x /opt/cadran/Cadran
   ```

3. **Deploy the hardened systemd service unit (`/etc/systemd/system/cadran.service`)**:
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

   # Security hardening
   NoNewPrivileges=true
   ProtectSystem=full
   ProtectHome=true
   PrivateTmp=true
   ProtectControlGroups=true

   # Environment
   Environment=ASPNETCORE_ENVIRONMENT=Production
   Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
   Environment=XDG_DATA_HOME=/opt/cadran/data

   [Install]
   WantedBy=multi-user.target
   ```

4. **Enable and start the service**:
   ```bash
   sudo systemctl daemon-reload
   sudo systemctl enable --now cadran.service
   sudo systemctl status cadran.service
   ```

5. **Inspect application logs**:
   ```bash
   journalctl -u cadran.service -f
   ```

### 3.4. Updating Cadran

An update replaces the program files and keeps your data. On its next start, Cadran applies any database schema changes automatically; there is no manual migration step.

**What an update must keep**

| Item | Windows (archive) | Linux (`systemd` service) |
| :--- | :--- | :--- |
| Database | `app\data\cadran.db` (with `-wal` and `-shm` files) | `/opt/cadran/data/cadran.db` |
| Backups | `app\backups\` | `/opt/cadran/backups/` |
| Saved database key | `%LOCALAPPDATA%\Cadran\dbkey.dat`, outside the install folder | `/opt/cadran/data/Cadran/dbkey.dat` (`XDG_DATA_HOME=/opt/cadran/data`) |
| Launcher settings | `launcher.json`, next to `Cadran.Launcher.exe` | — |
| Update script snapshots | `update-backups\` | `/opt/cadran/update-backups/` |

Neither archive contains a database, a key or `launcher.json`, so extracting a new version over an existing install does not overwrite them. Any change made to `appsettings.json` is overwritten: set such options as environment variables instead (NSSM `AppEnvironmentExtra`, `Environment=` lines of the `systemd` unit).

#### Using the Update Script

The archives published after 1.4.0 contain an update script next to the program, `update-cadran.ps1` on Windows and `update-cadran.sh` on Linux; both are also attached to each release. The script:
1. reads the installed version from the `VERSION` file (an installation from 1.4.0 or older has none and is always updated);
2. looks up the latest release on GitHub, or the one given with `-Version` / `--version`, and stops if the installation is already at that version;
3. downloads the archive and `SHA256SUMS.txt`, and stops if the hash does not match;
4. stops Cadran: the NSSM service, or the tray launcher and the server, on Windows; the `systemd` service, or the process started from the folder, on Linux;
5. saves the installation, without its `backups` folder, in `update-backups/` (the last three are kept);
6. extracts the new version over the installation and writes `VERSION`. If this step fails, the script puts the saved installation back, restarts what was running and stops with an error;
7. restarts what was running and waits for the server to answer. If it does not answer within 90 seconds, the script puts the saved installation back and restarts it.

The script is the only part of Cadran that connects to the Internet, and only when you run it.

**Windows**
```powershell
cd C:\Cadran
.\update-cadran.ps1 -CheckOnly
.\update-cadran.ps1
```
- When a service named `Cadran` exists, the script updates the service; otherwise it closes the launcher and the server, then starts the launcher again if it was running. Closing the launcher this way skips its exit backup: the snapshot in `update-backups\` replaces it.
- Run it from an elevated PowerShell when Cadran runs as a service. If script execution is disabled, run `powershell -ExecutionPolicy Bypass -File .\update-cadran.ps1`.
- Options: `-InstallDir` (default: the script's folder), `-Version`, `-Force` (reinstall the same version), `-ServiceName`, `-Url` (default: `http://localhost:<Port of launcher.json>`).

**Linux**
```bash
sudo bash /opt/cadran/update-cadran.sh --check
sudo bash /opt/cadran/update-cadran.sh
```
- When `cadran.service` exists and its `WorkingDirectory` is the installation folder, the script stops and restarts the service and reads the server address from the unit's `--urls`. Otherwise it stops the process started from the folder and prints the command to start it again.
- Options: `--dir` (default: the script's folder), `--version`, `--force`, `--service`, `--url`. `curl` must be installed.
- An update from 1.5.0 that stopped on `Cannot change ownership to uid 197609` left the service stopped: the 1.5.0 archive recorded Windows owners. Run the script again: archives from 1.5.1 on no longer carry them, and the script now puts the previous installation back if extraction fails.

**First update from 1.4.0 or older**: these archives do not contain the script yet. Download it into the installation folder once:
```powershell
Invoke-WebRequest https://raw.githubusercontent.com/curvecoder/Cadran/main/scripts/update-cadran.ps1 -OutFile C:\Cadran\update-cadran.ps1 -UseBasicParsing
```
```bash
sudo curl -fsSL -o /opt/cadran/update-cadran.sh https://raw.githubusercontent.com/curvecoder/Cadran/main/scripts/update-cadran.sh
```

To update without the script, follow the steps below.

#### Before Any Update

1. Download the new archive and `SHA256SUMS.txt` from the release page, then check the archive:
   ```powershell
   (Get-FileHash .\Cadran-1.5.0-win-x64.zip -Algorithm SHA256).Hash.ToLower()
   ```
   ```bash
   sha256sum -c --ignore-missing SHA256SUMS.txt
   ```
   The hash must match the line of `SHA256SUMS.txt` for that file.
2. Read the release notes for any step specific to that version.

#### Windows with the Tray Supervisor

1. Right-click the Cadran tray icon and choose **🚪 Quit Cadran**. The launcher stops the server and, when automatic backups are enabled, makes a backup on exit.
2. Copy the `app\data` folder somewhere outside the install folder as an extra safety copy.
3. Extract the new archive over the install folder, replacing existing files:
   ```powershell
   Expand-Archive -Path .\Cadran-1.5.0-win-x64.zip -DestinationPath C:\Cadran -Force
   ```
4. Start `Cadran.Launcher.exe`. With automatic backups enabled, it makes a backup on launch, then starts the new server.

Run the update under the same Windows account as before: the saved key is protected by DPAPI for that account. Under another account, Cadran asks for the database passphrase.

#### Windows Service (NSSM)

```powershell
nssm stop Cadran
Copy-Item C:\Cadran\app\data "C:\Cadran-backup-$(Get-Date -Format yyyyMMdd)" -Recurse
Expand-Archive -Path .\Cadran-1.5.0-win-x64.zip -DestinationPath $env:TEMP\cadran-update -Force
Copy-Item "$env:TEMP\cadran-update\app\*" C:\Cadran\app -Recurse -Force
nssm start Cadran
Get-Service -Name Cadran
```

Only the `app` folder of the archive is needed: the service runs `Cadran.exe` directly, without the launcher.

#### Linux (`systemd` Service)

```bash
sudo systemctl stop cadran.service
sudo tar -czf /var/backups/cadran-data-$(date +%Y%m%d).tar.gz -C /opt/cadran data backups
sudo tar -xzf Cadran-1.5.0-linux-x64.tar.gz -C /opt/cadran
sudo chown -R cadran:cadran /opt/cadran
sudo chmod +x /opt/cadran/Cadran
sudo systemctl start cadran.service
journalctl -u cadran.service -n 50
```

The archive's `data/` and `backups/` directories are empty, so extracting it over `/opt/cadran` leaves the existing database and backups in place. The `systemd` unit needs no change.

For an install run from an extracted folder (quick try), stop `./Cadran`, extract the new archive into the same folder and start it again. The saved key is in `~/.local/share/Cadran/dbkey.dat` (or `$XDG_DATA_HOME/Cadran/dbkey.dat`) and is not affected.

#### Going Back to the Previous Version

A database opened by a newer version may contain schema changes the previous version does not know. To roll back:
1. Stop Cadran (tray, `nssm stop Cadran` or `systemctl stop`).
2. Extract the previous archive in the same way.
3. Restore the copy of the data folder taken before the update, or the update script's snapshot in `update-backups/`, which holds the previous installation with its database (a folder on Windows, a `.tar.gz` archive on Linux). On Windows, the launcher can also restore a backup from its **Backups & Restore** tab with **🔄 Restore selected** while the server is stopped.

### 3.5. Air-Gapped & Offline Isolation
Cadran is 100% self-contained:
- All stylesheets, icons, and fonts (Inter, Bootstrap Icons) are embedded in local wwwroot bundles.
- No Content Delivery Networks (CDNs) or external asset URLs are referenced.
- Operates flawlessly in completely disconnected network environments, private homelabs, or air-gapped workstations.

---

## 4. Key Concepts & Financial Rationale

### 4.1. Real Date vs. Budget Imputation Date
A common budgeting issue occurs when end-of-month paychecks (e.g., deposited on April 28th) distort April cashflow instead of funding May expenses.
- **Real Date**: The physical date the bank processed the transaction (used for statement reconciliations).
- **Budget Imputation Date**: The accounting period the transaction finances. Rules can automatically shift late deposits to `+1 month`, keeping your monthly budget comparisons accurate.

### 4.2. Safe-to-Spend Calculation
$$\text{Safe-to-Spend} = \text{Current Checking Balance} - \sum \text{Pending Recurring Obligations until Next Paycheck}$$

Rather than waiting for scheduled bills to clear, Cadran reserves funds for anticipated recurring debits from day 1 of the billing cycle.

### 4.3. Security Model & Remote Access (VPN vs. Untested TOTP)
Cadran operates on a two-tier defense model (user identity partitioning and optional SQLite database-at-rest encryption with SQLCipher).

> [!WARNING]
> **Important Security Notice on Remote Access & TOTP 2FA**:
> Time-based One-Time Password (TOTP) two-factor authentication was initially implemented in the codebase with offline recovery keys. However, **this feature is untested and will be deprecated and removed in a future release**.
> Exposing Cadran directly to the public internet is strongly discouraged. Cadran is strictly designed as a local-first application. If you wish to access your Cadran instance remotely from outside your local network, you **must not** expose the web server port directly to the internet; use a secure private VPN tunnel such as **WireGuard** or Tailscale instead.

---

## 5. Functional Reference

### 5.1. Pattern Matching Syntax in Rules
| Pattern | Syntax | Example | Matches |
|---|---|---|---|
| **Exact** | Plain text | `NETFLIX` | Exact label `NETFLIX` |
| **Wildcard prefix/suffix** | `*` or `%` | `*AMAZON*` | Any transaction containing `AMAZON` |
| **Single character** | `?` | `TAXI ?` | `TAXI 1`, `TAXI A` |
| **Regular expression** | `^regex$` | `^(UBER\|BOLT)\s*TRIP` | Labels starting with `UBER TRIP` or `BOLT TRIP` |

### 5.2. Supported Import Formats
- **OFX 1.x / 2.x & QFX**: Full support for `<STMTTRN>`, `<FITID>`, `<TRNAMT>`, `<NAME>`, `<MEMO>`.
- **CSV**: Flexible column mapping profiles supporting custom delimiters (`;`, `,`, `\t`), date formats (`dd/MM/yyyy`, `yyyy-MM-dd`, `MM/dd/yyyy`), and decimal notations (`.` or `,`).
