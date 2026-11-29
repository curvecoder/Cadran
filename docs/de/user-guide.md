# Cadran - Benutzerhandbuch & Produktionsbetrieb

<p align="center">
  <strong>Sprachen:</strong>
  <a href="../user-guide.md">English</a> |
  <a href="../fr/user-guide.md">Français</a> |
  <a href="../es/user-guide.md">Español</a> |
  <strong>Deutsch</strong>
</p>

Willkommen im offiziellen Benutzerhandbuch für **Cadran**, eine moderne, datenschutzorientierte Plattform für persönliche Finanzen, Budgetierung und Vermögensverwaltung mit lokalem Datenfokus.

Dieses Handbuch ist nach dem **Diátaxis**-Framework strukturiert:
- 🎓 **[1. Schnellstart-Tutorial](#1-schnellstart-tutorial)** *(Lernorientiert)*: Schritt für Schritt Ihren Arbeitsbereich einrichten, den ersten Auszug importieren und Ihre Finanzlage in 10 Minuten überblicken.
- 🛠️ **[2. Praktische Anleitungen & Rezepte](#2-praktische-anleitungen--rezepte)** *(Aufgabenorientiert)*: Konkrete Abläufe für den Alltag (CSV-Profil-Erstellung, Belegaufteilung, Automatisierungsregeln, verschlüsselte Sicherungen).
- 🚀 **[3. Bereitstellung & Produktionsbetrieb](#3-bereitstellung--produktionsbetrieb)** *(Betriebsorientiert)*: Windows-Tray-Supervisor, Betrieb als Windows-Dienst mit NSSM, Linux-Archiv mit systemd-Absicherung, Aktualisierung einer Installation unter Windows und Linux sowie Offline-Betrieb (Air-Gap).
- 💡 **[4. Kernkonzepte & Finanzlogik](#4-kernkonzepte--finanzlogik)** *(Verständnisorientiert)*: Buchungsprinzipien, Reales Datum vs. Budgetzuordnungsdatum, Berechnung des verfügbaren Budgets und zweistufiges Sicherheitsmodell.
- 📖 **[5. Funktionsreferenz](#5-funktionsreferenz)** *(Informationsorientiert)*: Platzhaltersyntax, Importformate und Tastaturbedienung.

---

## 1. Schnellstart-Tutorial

### 1.1. Anwendung starten
1. **Programm starten**:
   - Unter Windows: Doppelklick auf `Cadran.Launcher.exe` (oder `dotnet run --project Ledger/Ledger.csproj` im Terminal ausführen).
   - Unter Linux: `./Cadran` ausführen oder den systemd-Dienst `cadran.service` starten.
2. **Weboberfläche öffnen**: Öffnen Sie Ihren Browser unter `http://localhost:5000`.
3. **Sprache auswählen**: Klicken Sie auf den Sprachumschalter (`EN` / `FR`) in der oberen Navigationsleiste.
4. **Benutzerkonto registrieren**:
   - Klicken Sie auf **Konto erstellen**.
   - Geben Sie Ihren Namen, Ihre E-Mail-Adresse und ein sicheres Passwort ein (mindestens 8 Zeichen mit Buchstaben und Zahlen).
   - Beim Erstellen initialisiert Cadran automatisch einen Standardkatalog für Einnahmen- und Ausgabenkategorien.

### 1.2. Erstes Bankkonto anlegen
1. Wechseln Sie in der Navigationsleiste auf **Konten** (`/Accounts`).
2. Klicken Sie auf **Neues Konto**.
3. Geben Sie Ihr Kreditinstitut an (z. B. `Deutsche Bank`, `ING`, `Commerzbank`, `Sparkasse`).
4. Vergeben Sie einen **Kontonamen** (z. B. `Hauptgirokonto`).
5. Wählen Sie den **Kontotyp** (Girokonto, Sparkonto, Depot, Kreditkarte) und die **Währung** (z. B. `EUR`, `USD`, `CHF`, `GBP`).
6. Tragen Sie Ihren **Eröffnungssaldo** vor dem ersten zu importierenden Kontoauszug ein und klicken Sie auf **Speichern**.

### 1.3. Ersten Kontoauszug importieren
1. Navigieren Sie zu **Import** (`/Import`).
2. Wählen Sie das Zielkonto im Dropdown-Menü aus.
3. Wählen Sie Ihr Dateiformat:
   - **OFX / QFX**: Natives Bankformat mit automatischer `<ACCTID>`-Validierung.
   - **CSV**: Flexibles getrenntes Textformat mit anpassbaren Profilen.
4. Ziehen Sie Ihre Bankdatei per Drag & Drop in den Upload-Bereich.
5. Prüfen Sie die Vorschau der Buchungen und klicken Sie auf **Import bestätigen**. Cadran sortiert Duplikate automatisch aus.

---

## 2. Praktische Anleitungen & Rezepte

### 2.1. Transaktion auf mehrere Kategorien aufteilen (Splitting)
Wenn ein Kassenbon Artikel unterschiedlicher Budgetbereiche umfasst (z. B. Lebensmittel und Bürobedarf):
1. Öffnen Sie **Buchungen** (`/Transactions`).
2. Klicken Sie auf die Transaktionszeile, um das Bearbeitungsfenster zu öffnen.
3. Wählen Sie **Transaktion aufteilen**.
4. Tragen Sie für jeden Teilbetrag die gewünschte Kategorie und optional einen Unterhändler ein.
5. Die Summe der Teilbeträge muss exakt dem ursprünglichen Gesamtbetrag entsprechen.
6. Klicken Sie auf **Aufteilung speichern**.

### 2.2. Kategorisierung mit der Regel-Engine automatisieren
1. Gehen Sie zu **Einstellungen > Automatisierungsregeln** (`/Rules`).
2. Klicken Sie auf **Neue Regel**.
3. Definieren Sie die Bedingungen:
   - **Muster für Buchungstext**: Platzhalter (`*AMZN*`, `NETFLIX%`) oder reguläre Ausdrücke (`^UBER\s*EATS`) verwenden.
   - **Kontofilter**: Auf ein bestimmtes Konto beschränken oder global anwenden.
   - **Betragsbereich**: Optionale Mindest- und Höchstgrenzen festlegen.
4. Definieren Sie die Folgeaktion:
   - Kategorie und Unterkategorie zuweisen.
   - Einheitlichen Zahlungsempfänger zuweisen.
   - Optional: **Auf nächsten Budgetmonat verschieben** aktivieren (+1 Monat Verschiebung).
5. Aktivieren Sie **Rückwirkend auf bestehende Buchungen anwenden**, um frühere Auszüge nachzupflegen.
6. Klicken Sie auf **Regel speichern**.

### 2.3. Wiederkehrende Ausgaben & Verfügbares Budget verwalten
1. Öffnen Sie **Wiederkehrende Ausgaben** (`/Recurring`).
2. Überprüfen Sie die automatisch erkannten Abonnements und Daueraufträge (Fitnessstudio, Streaming, Miete, Strom).
3. Bestätigen oder korrigieren Sie die Abbuchungsfrequenz (Monatlich, Quartalsweise, Jährlich) und den Fälligkeitstag.
4. Das **Verfügbare Budget** (*Safe-to-Spend*) zieht ausstehende Fixkosten im Laufe des Monats dynamisch von Ihrem aktuellen Saldo ab.

### 2.4. Berichte lesen: Dashboards und Pivot-Tabelle (TCD)
Öffnen Sie **Berichte & Grafiken** (`/Reports`). Die Seite hat zwei Registerkarten, **Dashboards** und **Pivot-Tabelle**.

**Dashboards**
1. Klicken Sie auf **Widget hinzufügen**, um eine Kennzahlkarte, ein Diagramm oder eine Liste auf dem aktuellen Dashboard zu platzieren. Um ein vorhandenes Widget zu ändern, öffnen Sie sein Menü und wählen **Bearbeiten**: Dasselbe Fenster öffnet sich mit Titel, Typ, Zeitraum, Breite, Kategorien, Konten und Anzahl der Top-Einträge des Widgets, und **Speichern** übernimmt die Änderungen. Wird ein Wert abgelehnt, bleibt das Fenster mit der Liste der Fehler geöffnet.
2. Die Auswahl **Konten** oben im Dashboard legt die ausgewerteten Konten fest. **Anwenden** gilt nur für die aktuelle Ansicht (die Auswahl zeigt dann **Nicht gespeicherte Auswahl**); **Als Standard speichern** speichert sie für dieses Dashboard. Solange keine Auswahl gespeichert ist, werden nur aktive Girokonten ausgewertet; kein angehaktes Konto bedeutet alle Konten.
3. Ein Widget kann eigene **Konten des Widgets** haben, die Vorrang vor der Auswahl des Dashboards haben.
4. Ziehen Sie ein Widget am Griff links neben seinem Titel, um seine Position im Raster zu ändern; das funktioniert auf einem Touchscreen auch mit dem Finger. Mit der Tastatur öffnen Sie das Menü des Widgets und verwenden **Nach oben** oder **Nach unten**. Die neue Reihenfolge wird sofort gespeichert, ohne die Seite neu zu laden; schlägt das Speichern fehl, erscheint eine Fehlermeldung und die vorherige Reihenfolge wird wiederhergestellt.
5. **Nettosaldo** = Einnahmen minus Ausgaben. **Ersparnis** summiert die Buchungen der als Ersparnis markierten Kategorien (eine Belastung ist eine Einzahlung, eine Gutschrift eine Entnahme) auf allen Konten, unabhängig von der Auswahl des Dashboards.

**Eine Kategorie als Ersparnis markieren**
Bearbeiten Sie unter **Kategorien** eine Kategorie oder Unterkategorie und aktivieren Sie **Ersparnis (Karte Ersparnis in Berichten)**. Kategorisieren Sie nur eine Seite einer internen Überweisung, sonst heben sich beide Seiten auf.

**Pivot-Tabelle (TCD)**
1. Wählen Sie die Dimensionen **Zeilen (Vertikale Achse)** und **Spalten (Horizontale Achse)** (Kategorien, Händler, Konten, Zeiträume), den **Zahlungsfluss** und die **Kennzahl**: **Summe**, **Durchschnitt pro Buchung** oder **Anzahl der Buchungen**.
2. Schränken Sie die ausgewerteten Konten mit **Konten filtern** ein; ohne Filter und ohne gespeicherte Standardansicht gilt die Auswahl des Standard-Dashboards.
3. Bei der Kennzahl **Summe** zeigt die Fußzeile **Summe Einnahmen**, **Summe Ausgaben** (ohne Ersparnisse), **Ersparnisse** (falls vorhanden) und den vorzeichenbehafteten **Saldo** = Einnahmen - Ausgaben - Ersparnisse, je Spalte, insgesamt und als Monatsdurchschnitt. Jeder Anteil (%) bezieht sich auf die Summe seiner Richtung.
4. Bei der Kennzahl **Durchschnitt pro Buchung** zeigt die Fußzeile den durchschnittlichen Betrag einer Einnahme, einer Ausgabe und einer Sparbuchung, ohne Saldo.
5. Klicken Sie auf eine Zelle, um die zugrunde liegenden Buchungen zu sehen, und verwenden Sie jederzeit **Als CSV exportieren**.

---

### 2.5. Eine Buchung manuell erfassen und mit dem Kontoauszug abgleichen

Über **Neue Buchung** im Buchungsregister lässt sich eine Buchung vor Eintreffen des Kontoauszugs erfassen. Manuelle Buchungen tragen das Kennzeichen „Manuelle Eingabe“ und lassen sich mit dem Filter **Herkunft** isolieren. Nach dem Import des Kontoauszugs **Manuelle Buchungen abgleichen** öffnen (oder dem Link im Importergebnis folgen): Jedes vorgeschlagene Paar stimmt in Konto, Typ und Betrag überein, die Daten liegen innerhalb der Duplikat-Toleranz. **Zusammenführen** behält die importierte Buchung, ergänzt deren leere Felder (Kategorie, Händler, Budgetdatum, Status, Notizen, Aufteilung) aus der manuellen Buchung und löscht diese.

## 3. Bereitstellung & Produktionsbetrieb

### 3.1. Windows-Tray-Supervisor (`Cadran.Launcher.exe`)
Auf Windows-Arbeitsplätzen bietet `Cadran.Launcher.exe` eine komfortable System-Tray-Integration:
- Läuft unaufdringlich im Infobereich neben der Uhr.
- Startet den Kestrel-Server und öffnet Ihren Standardbrowser automatisch.
- Führt beim Programmstart und beim Beenden zeitgestempelte Datenbank-Backups durch.
- Bietet ein Schnellmenü für **Protokolle anzeigen** und **Server neu starten**.

### 3.2. Betrieb als Windows-Dienst mit NSSM
Um Cadran dauerhaft im Hintergrund ohne aktive Benutzeranmeldung zu betreiben, empfiehlt sich **NSSM** (Non-Sucking Service Manager):

1. **NSSM installieren**:
   ```powershell
   # Über winget
   winget install NSSM.NSSM

   # Über Chocolatey
   choco install nssm

   # Über Scoop
   scoop install nssm
   ```

2. **Dienst einrichten und starten**:
   ```powershell
   # Pfade definieren
   $serviceName = "Cadran"
   $binaryPath = "C:\Cadran\app\Cadran.exe"
   $appDir = "C:\Cadran\app"

   # Dienst anlegen
   nssm install $serviceName $binaryPath
   nssm set $serviceName AppDirectory $appDir
   nssm set $serviceName AppParameters "--urls http://0.0.0.0:5000"
   nssm set $serviceName Start SERVICE_AUTO_START

   # Umgebungsvariablen setzen
   nssm set $serviceName AppEnvironmentExtra "ASPNETCORE_ENVIRONMENT=Production" "Server__AllowNetworkAccess=true"

   # Dienst starten
   nssm start $serviceName
   ```

3. **Status prüfen**:
   ```powershell
   Get-Service -Name Cadran
   ```

### 3.3. Linux-Betrieb in Produktion

Cadran wird für Linux x64 als einzelnes Archiv ausgeliefert, `Cadran-*-linux-x64.tar.gz`. Es ist in sich geschlossen (self-contained): Es enthält die .NET 9-Laufzeit und die SQLCipher-Engine, auf dem System muss keine Laufzeit installiert werden. Das Archiv enthält die ausführbare Datei `Cadran`, die leeren Verzeichnisse `data/` und `backups/`, `README.md` und `LICENSE`.

#### Schnelltest aus dem Archiv

```bash
mkdir cadran && tar -xzf Cadran-1.4.0-linux-x64.tar.gz -C cadran
cd cadran && ./Cadran --urls http://0.0.0.0:5000
```

Beim ersten Start legt Cadran `data/cadran.db` an und initialisiert sie.

#### Installation als `systemd`-Dienst

Für den dauerhaften Betrieb als Hintergrunddienst auf einem Heimserver, VPS oder dedizierten Rechner, beim Systemstart gestartet und von `systemd` überwacht.

1. **Systembenutzer und Zielverzeichnis anlegen**:
   ```bash
   sudo useradd --system --shell /usr/sbin/nologin --home-dir /opt/cadran cadran
   sudo mkdir -p /opt/cadran
   ```

2. **Archiv entpacken und Berechtigungen anpassen**:
   ```bash
   sudo tar -xzf Cadran-1.0.0-linux-x64.tar.gz -C /opt/cadran
   sudo chown -R cadran:cadran /opt/cadran
   sudo chmod +x /opt/cadran/Cadran
   ```

3. **Gehärtete systemd-Dienstdatei anlegen (`/etc/systemd/system/cadran.service`)**:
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

   # Sicherheitsabsicherung
   NoNewPrivileges=true
   ProtectSystem=full
   ProtectHome=true
   PrivateTmp=true
   ProtectControlGroups=true

   # Umgebung
   Environment=ASPNETCORE_ENVIRONMENT=Production
   Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
   Environment=XDG_DATA_HOME=/opt/cadran/data

   [Install]
   WantedBy=multi-user.target
   ```

4. **Dienst aktivieren und starten**:
   ```bash
   sudo systemctl daemon-reload
   sudo systemctl enable --now cadran.service
   sudo systemctl status cadran.service
   ```

5. **Anwendungsprotokolle einsehen**:
   ```bash
   journalctl -u cadran.service -f
   ```

### 3.4. Cadran aktualisieren

Eine Aktualisierung ersetzt die Programmdateien und behält Ihre Daten. Beim nächsten Start wendet Cadran Änderungen am Datenbankschema automatisch an; eine manuelle Migration ist nicht nötig.

**Was eine Aktualisierung erhalten muss**

| Element | Windows (Archiv) | Linux (`systemd`-Dienst) |
| :--- | :--- | :--- |
| Datenbank | `app\data\cadran.db` (mit den Dateien `-wal` und `-shm`) | `/opt/cadran/data/cadran.db` |
| Sicherungen | `app\backups\` | `/opt/cadran/backups/` |
| Gespeicherter Datenbankschlüssel | `%LOCALAPPDATA%\Cadran\dbkey.dat`, außerhalb des Installationsordners | `/opt/cadran/data/Cadran/dbkey.dat` (`XDG_DATA_HOME=/opt/cadran/data`) |
| Launcher-Einstellungen | `launcher.json`, neben `Cadran.Launcher.exe` | — |
| Schnappschüsse des Aktualisierungsskripts | `update-backups\` | `/opt/cadran/update-backups/` |

Keines der Archive enthält eine Datenbank, einen Schlüssel oder `launcher.json`; das Entpacken einer neuen Version über eine bestehende Installation überschreibt sie daher nicht. Änderungen an `appsettings.json` werden dagegen überschrieben: Setzen Sie solche Optionen stattdessen als Umgebungsvariablen (NSSM `AppEnvironmentExtra`, `Environment=`-Zeilen der `systemd`-Unit).

#### Das Aktualisierungsskript verwenden

Die nach 1.4.0 veröffentlichten Archive enthalten neben dem Programm ein Aktualisierungsskript, `update-cadran.ps1` unter Windows und `update-cadran.sh` unter Linux; beide sind auch jeder Release beigefügt. Das Skript:
1. liest die installierte Version aus der Datei `VERSION` (eine Installation von 1.4.0 oder älter hat keine und wird immer aktualisiert);
2. sucht die neueste Release auf GitHub oder die mit `-Version` / `--version` angegebene und bricht ab, wenn die Installation bereits diese Version hat;
3. lädt das Archiv und `SHA256SUMS.txt` herunter und bricht ab, wenn der Hash nicht übereinstimmt;
4. stoppt Cadran: unter Windows den NSSM-Dienst oder den Launcher und den Server; unter Linux den `systemd`-Dienst oder den aus dem Ordner gestarteten Prozess;
5. sichert die Installation ohne ihren Ordner `backups` in `update-backups/` (die letzten drei bleiben erhalten);
6. entpackt die neue Version über die Installation und schreibt `VERSION`. Schlägt dieser Schritt fehl, stellt das Skript die gesicherte Installation wieder her, startet neu, was lief, und bricht mit einem Fehler ab;
7. startet neu, was lief, und wartet, bis der Server antwortet. Antwortet er nicht innerhalb von 90 Sekunden, stellt das Skript die gesicherte Installation wieder her und startet sie neu.

Das Skript ist der einzige Teil von Cadran, der eine Internetverbindung aufbaut, und nur, wenn Sie es ausführen.

**Windows**
```powershell
cd C:\Cadran
.\update-cadran.ps1 -CheckOnly
.\update-cadran.ps1
```
- Existiert ein Dienst namens `Cadran`, aktualisiert das Skript den Dienst; andernfalls schließt es den Launcher und den Server und startet den Launcher erneut, wenn er lief. So geschlossen, erstellt der Launcher keine Sicherung beim Beenden: Der Schnappschuss in `update-backups\` ersetzt sie.
- Führen Sie es in einer PowerShell mit Administratorrechten aus, wenn Cadran als Dienst läuft. Ist die Skriptausführung deaktiviert, starten Sie `powershell -ExecutionPolicy Bypass -File .\update-cadran.ps1`.
- Optionen: `-InstallDir` (Standard: Ordner des Skripts), `-Version`, `-Force` (dieselbe Version neu installieren), `-ServiceName`, `-Url` (Standard: `http://localhost:<Port aus launcher.json>`).

**Linux**
```bash
sudo bash /opt/cadran/update-cadran.sh --check
sudo bash /opt/cadran/update-cadran.sh
```
- Existiert `cadran.service` und ist sein `WorkingDirectory` der Installationsordner, stoppt und startet das Skript den Dienst und liest die Serveradresse aus `--urls` der Unit. Andernfalls stoppt es den aus dem Ordner gestarteten Prozess und gibt den Befehl zum erneuten Start aus.
- Optionen: `--dir` (Standard: Ordner des Skripts), `--version`, `--force`, `--service`, `--url`. `curl` muss installiert sein.
- Eine Aktualisierung von 1.5.0, die bei `Cannot change ownership to uid 197609` abbrach, hat den Dienst gestoppt zurückgelassen: Das Archiv 1.5.0 enthielt die Windows-Besitzer. Führen Sie das Skript erneut aus: Archive ab 1.5.1 enthalten sie nicht mehr, und das Skript stellt jetzt die vorherige Installation wieder her, wenn das Entpacken fehlschlägt.

**Erste Aktualisierung von 1.4.0 oder älter**: Diese Archive enthalten das Skript noch nicht. Laden Sie es einmalig in den Installationsordner herunter:
```powershell
Invoke-WebRequest https://raw.githubusercontent.com/curvecoder/Cadran/main/scripts/update-cadran.ps1 -OutFile C:\Cadran\update-cadran.ps1 -UseBasicParsing
```
```bash
sudo curl -fsSL -o /opt/cadran/update-cadran.sh https://raw.githubusercontent.com/curvecoder/Cadran/main/scripts/update-cadran.sh
```

Um ohne das Skript zu aktualisieren, folgen Sie den Schritten unten.

#### Vor jeder Aktualisierung

1. Laden Sie das neue Archiv und `SHA256SUMS.txt` von der Release-Seite herunter und prüfen Sie das Archiv:
   ```powershell
   (Get-FileHash .\Cadran-1.5.0-win-x64.zip -Algorithm SHA256).Hash.ToLower()
   ```
   ```bash
   sha256sum -c --ignore-missing SHA256SUMS.txt
   ```
   Der Hash muss mit der Zeile dieser Datei in `SHA256SUMS.txt` übereinstimmen.
2. Lesen Sie die Versionshinweise auf versionsspezifische Schritte.

#### Windows mit dem Tray-Supervisor

1. Klicken Sie mit der rechten Maustaste auf das Cadran-Symbol im Infobereich und wählen Sie **🚪 Cadran beenden**. Der Launcher stoppt den Server und erstellt bei aktivierten automatischen Sicherungen eine Sicherung beim Beenden.
2. Kopieren Sie den Ordner `app\data` als zusätzliche Sicherheitskopie außerhalb des Installationsordners.
3. Entpacken Sie das neue Archiv über den Installationsordner und ersetzen Sie vorhandene Dateien:
   ```powershell
   Expand-Archive -Path .\Cadran-1.5.0-win-x64.zip -DestinationPath C:\Cadran -Force
   ```
4. Starten Sie `Cadran.Launcher.exe`. Bei aktivierten automatischen Sicherungen erstellt er beim Start eine Sicherung und startet dann den neuen Server.

Führen Sie die Aktualisierung unter demselben Windows-Konto wie zuvor aus: Der gespeicherte Schlüssel ist per DPAPI an dieses Konto gebunden. Unter einem anderen Konto fragt Cadran nach der Passphrase der Datenbank.

#### Windows-Dienst (NSSM)

```powershell
nssm stop Cadran
Copy-Item C:\Cadran\app\data "C:\Cadran-backup-$(Get-Date -Format yyyyMMdd)" -Recurse
Expand-Archive -Path .\Cadran-1.5.0-win-x64.zip -DestinationPath $env:TEMP\cadran-update -Force
Copy-Item "$env:TEMP\cadran-update\app\*" C:\Cadran\app -Recurse -Force
nssm start Cadran
Get-Service -Name Cadran
```

Nur der Ordner `app` des Archivs wird benötigt: Der Dienst führt `Cadran.exe` direkt aus, ohne den Launcher.

#### Linux (`systemd`-Dienst)

```bash
sudo systemctl stop cadran.service
sudo tar -czf /var/backups/cadran-data-$(date +%Y%m%d).tar.gz -C /opt/cadran data backups
sudo tar -xzf Cadran-1.5.0-linux-x64.tar.gz -C /opt/cadran
sudo chown -R cadran:cadran /opt/cadran
sudo chmod +x /opt/cadran/Cadran
sudo systemctl start cadran.service
journalctl -u cadran.service -n 50
```

Die Verzeichnisse `data/` und `backups/` des Archivs sind leer; das Entpacken über `/opt/cadran` lässt die vorhandene Datenbank und die Sicherungen unverändert. Die `systemd`-Unit bleibt unverändert.

Bei einer Installation, die aus einem entpackten Ordner läuft (Schnelltest), stoppen Sie `./Cadran`, entpacken das neue Archiv in denselben Ordner und starten erneut. Der gespeicherte Schlüssel liegt in `~/.local/share/Cadran/dbkey.dat` (oder `$XDG_DATA_HOME/Cadran/dbkey.dat`) und bleibt unberührt.

#### Zur vorherigen Version zurückkehren

Eine von einer neueren Version geöffnete Datenbank kann Schemaänderungen enthalten, die die vorherige Version nicht kennt. So kehren Sie zurück:
1. Stoppen Sie Cadran (Infobereich, `nssm stop Cadran` oder `systemctl stop`).
2. Entpacken Sie das vorherige Archiv auf dieselbe Weise.
3. Stellen Sie die vor der Aktualisierung erstellte Kopie des Datenordners wieder her oder den Schnappschuss des Aktualisierungsskripts in `update-backups/`, der die vorherige Installation samt Datenbank enthält (unter Windows ein Ordner, unter Linux ein `.tar.gz`-Archiv). Unter Windows kann der Launcher bei gestopptem Server auch eine Sicherung über die Registerkarte **Sicherungen & Wiederherstellung** mit **🔄 Auswahl wiederherstellen** wiederherstellen.

### 3.5. Air-Gapped & Offline-Isolation
Cadran arbeitet zu 100 % unabhängig vom Internet:
- Alle Stylesheets, Symbole und Schriftarten (Inter, Bootstrap Icons) sind lokal in `wwwroot` eingebettet.
- Keine Verbindung zu CDNs oder externen Webservern erforderlich.
- Zuverlässiger Betrieb in isolierten Netzwerken, privaten Heimlaboren oder luftspaltgesicherten Arbeitsplätzen.

---

## 4. Kernkonzepte & Finanzlogik

### 4.1. Reales Buchungsdatum vs. Budgetzuordnungsdatum
Ein typisches Problem bei der Budgetplanung: Am Monatsende gutgeschriebene Gehälter (z. B. am 28. April) verzerren den Cashflow des Aprils, obwohl sie die Kosten des Folgemonats Mai decken sollen.
- **Reales Datum**: Das tatsächliche Valutadatum der Bank (relevant für den Kontenabgleich).
- **Budgetzuordnungsdatum**: Der wirtschaftliche Zeitraum, für den die Buchung bestimmt ist. Automatisierungsregeln können späte Gehälter um `+1 Monat` verschieben, um Monatsvergleiche aussagekräftig zu halten.

### 4.2. Berechnung des verfügbaren Budgets (Safe-to-Spend)
$$\text{Verfügbares Budget} = \text{Aktueller Kontostand} - \sum \text{Ausstehende Fixkosten bis zum nächsten Gehalt}$$

Statt zu warten, bis regelmäßige Rechnungen abgebucht werden, reserviert Cadran diese Beträge ab Tag 1 des Budgetzyklus.

### 4.3. Sicherheitsmodell & Fernzugriff (VPN vs. Ungetestetes TOTP)
Cadran setzt auf ein zweistufiges Sicherheitsmodell (Benutzerdatenisolation und optionale SQLite-Verschlüsselung im Ruhezustand via SQLCipher).

> [!WARNING]
> **Kritischer Sicherheitshinweis zu Fernzugriff & TOTP 2FA**:
> Die zeitbasierte Einmalpasswort-Authentifizierung (TOTP) wurde ursprünglich mit Offline-Wiederherstellungsschlüsseln implementiert. Diese Funktion ist jedoch **nicht getestet und wird in einer künftigen Version entfernt**.
> Eine direkte Freigabe von Cadran im offenen Internet wird dringend abgeraten. Cadran ist ausschließlich für den lokalen Betrieb konzipiert. Falls Sie aus der Ferne auf Ihr System zugreifen möchten, leiten Sie den Webserver-Port **nicht** direkt ins Internet weiter, sondern verwenden Sie stets einen sicheren VPN-Tunnel wie **WireGuard** oder Tailscale.

---

## 5. Funktionsreferenz

### 5.1. Syntax für Regelmuster
| Muster | Syntax | Beispiel | Bedeutung |
|---|---|---|---|
| **Exakt** | Normaler Text | `NETFLIX` | Exakter Text `NETFLIX` |
| **Präfix-/Suffix-Platzhalter** | `*` oder `%` | `*AMAZON*` | Jede Buchung, die `AMAZON` enthält |
| **Einzelzeichen** | `?` | `TAXI ?` | `TAXI 1`, `TAXI A` |
| **Regulärer Ausdruck** | `^regex$` | `^(UBER\|BOLT)\s*FAHRT` | Texte, die mit `UBER FAHRT` oder `BOLT FAHRT` beginnen |

### 5.2. Unterstützte Importformate
- **OFX 1.x / 2.x & QFX**: Vollständige Unterstützung für die Tags `<STMTTRN>`, `<FITID>`, `<TRNAMT>`, `<NAME>`, `<MEMO>`.
- **CSV**: Flexible Zuordnungsprofile mit Unterstützung für Trennzeichen (`;`, `,`, `\t`), Datumsformate (`dd/MM/yyyy`, `yyyy-MM-dd`, `MM/dd/yyyy`) und Dezimaltrennzeichen (`.` oder `,`).
