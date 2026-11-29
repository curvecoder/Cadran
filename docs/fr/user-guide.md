# Cadran - Guide Utilisateur & Exploitation en Production

<p align="center">
  <strong>Langues :</strong>
  <a href="../user-guide.md">English</a> |
  <strong>Français</strong> |
  <a href="../es/user-guide.md">Español</a> |
  <a href="../de/user-guide.md">Deutsch</a>
</p>

Bienvenue dans le manuel d'utilisation officiel de **Cadran**, une plateforme moderne, locale et souveraine dédiée aux finances personnelles, au suivi budgétaire et à la gestion de patrimoine.

Ce guide est structuré selon le framework documentaire **Diátaxis** :
- 🎓 **[1. Tutoriel de Prise en Main](#1-tutoriel-de-prise-en-main)** *(Apprentissage)* : Un parcours pas à pas pour configurer votre espace, importer votre premier relevé et inspecter votre santé financière en 10 minutes.
- 🛠️ **[2. Guides Pratiques & Recettes](#2-guides-pratiques--recettes)** *(Orienté tâches)* : Procédures détaillées pour les opérations courantes (profils d'import CSV, ventilation de tickets, règles d'automatisation, sauvegardes chiffrées).
- 🚀 **[3. Déploiement & Exploitation en Production](#3-d%C3%A9ploiement--exploitation-en-production)** *(Opérationnel)* : Superviseur Windows Tray, exécution en service Windows avec NSSM, archive Linux avec unité systemd durcie, mise à jour d'une installation sous Windows et Linux, et environnements air-gapped.
- 💡 **[4. Concepts Clés & Logique Financière](#4-concepts-cl%C3%A9s--logique-financi%C3%A8re)** *(Compréhension)* : Principes comptables, Date Réelle vs Date d'Imputation Budgétaire, calcul du Reste à Vivre, et modèle de sécurité à deux niveaux.
- 📖 **[5. Référence Fonctionnelle](#5-r%C3%A9f%C3%A9rence-fonctionnelle)** *(Information)* : Syntaxe des motifs et jokers, formats d'import et navigation au clavier.

---

## 1. Tutoriel de Prise en Main

### 1.1. Démarrer l'Application
1. **Lancer le binaire** :
   - Sous Windows : Double-cliquez sur `Cadran.Launcher.exe` (ou exécutez `dotnet run --project Ledger/Ledger.csproj`).
   - Sous Linux : Exécutez `./Cadran` ou démarrez le service systemd `cadran.service`.
2. **Accéder à l'Interface Web** : Ouvrez votre navigateur sur `http://localhost:5000`.
3. **Sélectionner la Langue** : Cliquez sur le sélecteur de langue (`EN` / `FR`) dans la barre de navigation.
4. **Créer Votre Compte** :
   - Cliquez sur **Créer un compte**.
   - Renseignez votre nom complet, adresse e-mail et un mot de passe sécurisé (au moins 8 caractères, mêlant lettres et chiffres).
   - Lors de la création, Cadran initialise automatiquement un catalogue complet de catégories de revenus et de dépenses par défaut.

### 1.2. Créer Votre Premier Compte Bancaire
1. Dans la barre de navigation, rendez-vous dans **Comptes** (`/Accounts`).
2. Cliquez sur **Nouveau Compte**.
3. Renseignez l'établissement bancaire (ex. `BoursoBank`, `BNP Paribas`, `Crédit Agricole`, `CIC`).
4. Définissez le **Nom du compte** (ex. `Compte Courant Principal`).
5. Choisissez le **Type de compte** (Courant, Épargne, Investissement, Carte de crédit) et la **Devise** (ex. `EUR`, `USD`, `GBP`, `CHF`).
6. Saisissez votre **Solde initial** avant le premier relevé importé, puis cliquez sur **Enregistrer**.

### 1.3. Importer Votre Premier Relevé
1. Rendez-vous dans **Imports** (`/Import`).
2. Sélectionnez le compte cible dans la liste déroulante.
3. Choisissez le format de votre fichier :
   - **OFX / QFX** : Format bancaire natif avec validation automatique du numéro de compte `<ACCTID>`.
   - **CSV** : Fichier texte délimité avec profil de correspondance configurable.
4. Glissez-déposez votre relevé bancaire.
5. Contrôlez l'aperçu des écritures et cliquez sur **Confirmer l'import**. Cadran filtre automatiquement les éventuels doublons.

---

## 2. Guides Pratiques & Recettes

### 2.1. Ventiler une Transaction sur Plusieurs Catégories
Lorsqu'un ticket de caisse comporte des achats relevant de postes budgétaires distincts (ex. courses alimentaires et fournitures de bureau) :
1. Rendez-vous dans **Transactions** (`/Transactions`).
2. Cliquez sur la ligne de la transaction pour ouvrir le panneau d'édition.
3. Cliquez sur **Ventiler la transaction**.
4. Spécifiez pour chaque ligne le montant, la catégorie et le sous-tiers facultatif.
5. La somme des lignes de ventilation doit égaler exactement le montant total de la transaction d'origine.
6. Cliquez sur **Enregistrer la ventilation**.

### 2.2. Automatiser la Catégorisation avec le Moteur de Règles
1. Accédez à **Paramètres > Règles d'automatisation** (`/Rules`).
2. Cliquez sur **Nouvelle règle**.
3. Définissez les critères de correspondance :
   - **Motif du libellé** : Utilisez des jokers (`*AMZN*`, `NETFLIX%`) ou des expressions régulières (`^UBER\s*EATS`).
   - **Filtre de compte** : Ciblez un compte précis ou appliquez la règle globalement.
   - **Plage de montants** : Bornes minimale et maximale optionnelles.
4. Définissez l'action cible :
   - Assigner la catégorie et la sous-catégorie.
   - Assigner le tiers / commerçant normalisé.
   - Optionnel : Activer **Décaler au mois budgétaire suivant** (décalage de +1 mois).
5. Cochez **Appliquer rétroactivement aux écritures existantes** pour retraiter l'historique.
6. Cliquez sur **Enregistrer la règle**.

### 2.3. Gérer les Charges Récurrentes & le Reste à Vivre
1. Rendez-vous dans **Charges Récurrentes** (`/Recurring`).
2. Examinez les abonnements et factures périodiques détectés automatiquement (abonnements, loyer, énergie, forfaits).
3. Confirmez ou ajustez la fréquence de prélèvement (Mensuelle, Trimestrielle, Annuelle) et le jour prévu.
4. L'indicateur **Reste à Vivre** (*Safe-to-Spend*) déduit dynamiquement de votre solde courant les engagements récurrents à venir jusqu'au prochain revenu prévu.

### 2.4. Lire les rapports : tableaux de bord et tableau croisé dynamique (TCD)
Ouvrez **Rapports & Graphiques** (`/Reports`). La page a deux onglets, **Tableaux de bord** et **Tableau croisé dynamique (TCD)**.

**Tableaux de bord**
1. Cliquez sur **Ajouter un widget** pour placer une vignette, un graphique ou une liste sur le tableau de bord affiché. Pour changer un widget existant, ouvrez son menu et choisissez **Modifier** : la même fenêtre s'ouvre avec son titre, son type, sa période, sa largeur, ses catégories, ses comptes et son nombre d'éléments du top, et **Enregistrer** applique les changements. Si une valeur est refusée, la fenêtre reste ouverte avec la liste des erreurs.
2. Le sélecteur **Comptes**, en tête du tableau de bord, choisit les comptes analysés. **Appliquer** vaut pour l'affichage en cours (le sélecteur indique alors **Sélection non enregistrée**) ; **Enregistrer par défaut** la conserve pour ce tableau de bord. Tant qu'aucune sélection n'est enregistrée, seuls les comptes courants actifs sont analysés ; aucun compte coché signifie tous les comptes.
3. Un widget peut avoir ses propres **Comptes du widget**, qui priment sur la sélection du tableau de bord.
4. Faites glisser un widget par la poignée située à gauche de son titre pour changer sa place dans la grille ; le geste fonctionne aussi au doigt sur un écran tactile. Au clavier, ouvrez le menu du widget et utilisez **Monter** ou **Descendre**. Le nouvel ordre est enregistré aussitôt, sans rechargement de la page ; si l'enregistrement échoue, un message d'erreur s'affiche et l'ordre précédent revient.
5. **Solde net** = revenus moins dépenses. **Épargne** additionne les opérations des catégories marquées Épargne (un débit est un versement, un crédit un retrait) sur tous les comptes, quelle que soit la sélection du tableau de bord.

**Marquer une catégorie comme épargne**
Dans **Catégories**, modifiez une catégorie ou une sous-catégorie et activez **Épargne (vignette Épargne des rapports)**. Ne catégorisez qu'un côté d'un virement interne : sinon, les deux côtés s'annulent.

**Tableau croisé dynamique (TCD)**
1. Choisissez les dimensions **Lignes (Axe vertical)** et **Colonnes (Axe horizontal)** (catégories, commerçants, comptes, périodes), la **Nature du flux** et la **Métrique** : **Somme**, **Moyenne par opération** ou **Nombre d'opérations**.
2. Restreignez les comptes analysés avec **Filtrer les comptes** ; sans filtre ni vue par défaut enregistrée, la sélection du tableau de bord par défaut s'applique.
3. En métrique **Somme**, le pied affiche **Total revenus**, **Total dépenses** (hors épargne), **Épargne** (s'il y en a) et le **Solde** signé = revenus - dépenses - épargne, par colonne, au total et en moyenne mensuelle. Chaque part (%) est rapportée au total de son sens.
4. En métrique **Moyenne par opération**, le pied affiche le montant moyen d'un revenu, d'une dépense et d'une opération d'épargne, sans solde.
5. Cliquez sur une cellule pour voir les opérations qui la composent, et utilisez **Exporter en CSV** à tout moment.

---

### 2.5. Saisir une opération à la main et la rapprocher du relevé

Le bouton **Nouvelle opération** du registre des opérations ajoute une opération avant l'arrivée du relevé. Les saisies manuelles portent le badge « Saisie manuelle » et se isolent avec le filtre **Origine**. Après l'import du relevé, ouvrir **Rapprocher les saisies** (ou suivre le lien affiché dans le résultat de l'import) : chaque paire proposée partage le compte, le type et le montant, avec des dates dans la tolérance des doublons. **Fusionner** conserve l'opération importée, complète ses champs vides (catégorie, tiers, date budgétaire, statut, notes, ventilation) avec ceux de la saisie, puis supprime la saisie.

## 3. Déploiement & Exploitation en Production

### 3.1. Superviseur Windows Tray (`Cadran.Launcher.exe`)
Pour les environnements de bureau Windows, `Cadran.Launcher.exe` fournit une intégration discrète :
- Se loge dans la zone de notification Windows (près de l'horloge).
- Démarre automatiquement le serveur Kestrel et ouvre votre navigateur par défaut.
- Exécute des sauvegardes compressées et horodatées de la base de données au lancement et à la fermeture.
- Propose un menu contextuel en un clic : **Afficher les journaux** et **Redémarrer le serveur**.

### 3.2. Exécution en Service Windows Durci (NSSM)
Pour exécuter Cadran en arrière-plan permanent sans nécessiter l'ouverture d'une session utilisateur interactive, utilisez **NSSM** (Non-Sucking Service Manager) :

1. **Installer NSSM** :
   ```powershell
   # Via winget
   winget install NSSM.NSSM

   # Via Chocolatey
   choco install nssm

   # Via Scoop
   scoop install nssm
   ```

2. **Configurer et Installer le Service** :
   ```powershell
   # Définir les chemins
   $serviceName = "Cadran"
   $binaryPath = "C:\Cadran\app\Cadran.exe"
   $appDir = "C:\Cadran\app"

   # Installer le service
   nssm install $serviceName $binaryPath
   nssm set $serviceName AppDirectory $appDir
   nssm set $serviceName AppParameters "--urls http://0.0.0.0:5000"
   nssm set $serviceName Start SERVICE_AUTO_START

   # Définir les variables d'environnement
   nssm set $serviceName AppEnvironmentExtra "ASPNETCORE_ENVIRONMENT=Production" "Server__AllowNetworkAccess=true"

   # Démarrer le service
   nssm start $serviceName
   ```

3. **Vérifier l'État du Service** :
   ```powershell
   Get-Service -Name Cadran
   ```

### 3.3. Déploiement Linux en production

Cadran est distribué pour Linux x64 sous la forme d'une archive unique, `Cadran-*-linux-x64.tar.gz`. Elle est autonome (self-contained) : elle embarque le runtime .NET 9 et le moteur SQLCipher, aucun runtime n'est à installer sur la machine. L'archive contient l'exécutable `Cadran`, les dossiers vides `data/` et `backups/`, `README.md` et `LICENSE`.

#### Essai rapide depuis l'archive

```bash
mkdir cadran && tar -xzf Cadran-1.4.0-linux-x64.tar.gz -C cadran
cd cadran && ./Cadran --urls http://0.0.0.0:5000
```

Au premier lancement, Cadran crée et initialise `data/cadran.db`.

#### Installation comme service `systemd`

À utiliser pour faire tourner Cadran en service d'arrière-plan permanent sur un serveur domestique, un VPS ou une machine dédiée, démarré au boot et supervisé par `systemd`.

1. **Créer un utilisateur système dédié sans privilèges et l'arborescence** :
   ```bash
   sudo useradd --system --shell /usr/sbin/nologin --home-dir /opt/cadran cadran
   sudo mkdir -p /opt/cadran
   ```

2. **Extraire l'archive et ajuster les permissions** :
   ```bash
   sudo tar -xzf Cadran-1.0.0-linux-x64.tar.gz -C /opt/cadran
   sudo chown -R cadran:cadran /opt/cadran
   sudo chmod +x /opt/cadran/Cadran
   ```

3. **Déployer l'unité de service systemd durcie (`/etc/systemd/system/cadran.service`)** :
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

   # Durcissement de sécurité
   NoNewPrivileges=true
   ProtectSystem=full
   ProtectHome=true
   PrivateTmp=true
   ProtectControlGroups=true

   # Environnement
   Environment=ASPNETCORE_ENVIRONMENT=Production
   Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false
   Environment=XDG_DATA_HOME=/opt/cadran/data

   [Install]
   WantedBy=multi-user.target
   ```

4. **Activer et démarrer le service** :
   ```bash
   sudo systemctl daemon-reload
   sudo systemctl enable --now cadran.service
   sudo systemctl status cadran.service
   ```

5. **Consulter les journaux d'application** :
   ```bash
   journalctl -u cadran.service -f
   ```

### 3.4. Mettre à jour Cadran

Une mise à jour remplace les fichiers du programme et conserve vos données. Au démarrage suivant, Cadran applique automatiquement les évolutions du schéma de la base ; aucune migration manuelle n'est à faire.

**Ce qu'une mise à jour doit conserver**

| Élément | Windows (archive) | Linux (service `systemd`) |
| :--- | :--- | :--- |
| Base de données | `app\data\cadran.db` (avec les fichiers `-wal` et `-shm`) | `/opt/cadran/data/cadran.db` |
| Sauvegardes | `app\backups\` | `/opt/cadran/backups/` |
| Clé de base enregistrée | `%LOCALAPPDATA%\Cadran\dbkey.dat`, hors du dossier d'installation | `/opt/cadran/data/Cadran/dbkey.dat` (`XDG_DATA_HOME=/opt/cadran/data`) |
| Réglages du lanceur | `launcher.json`, à côté de `Cadran.Launcher.exe` | — |
| Instantanés du script de mise à jour | `update-backups\` | `/opt/cadran/update-backups/` |

Aucune archive ne contient de base, de clé ni de `launcher.json` : extraire une nouvelle version par-dessus une installation existante ne les écrase pas. En revanche, toute modification de `appsettings.json` est écrasée : définissez plutôt ces options en variables d'environnement (`AppEnvironmentExtra` de NSSM, lignes `Environment=` de l'unité `systemd`).

#### Utiliser le script de mise à jour

Les archives publiées après la 1.4.0 contiennent un script de mise à jour à côté du programme, `update-cadran.ps1` sous Windows et `update-cadran.sh` sous Linux ; les deux sont aussi joints à chaque release. Le script :
1. lit la version installée dans le fichier `VERSION` (une installation 1.4.0 ou antérieure n'en a pas et est toujours mise à jour) ;
2. recherche la dernière release sur GitHub, ou celle donnée par `-Version` / `--version`, et s'arrête si l'installation est déjà à cette version ;
3. télécharge l'archive et `SHA256SUMS.txt`, et s'arrête si l'empreinte ne correspond pas ;
4. arrête Cadran : le service NSSM, ou le lanceur et le serveur, sous Windows ; le service `systemd`, ou le processus lancé depuis le dossier, sous Linux ;
5. enregistre l'installation, sans son dossier `backups`, dans `update-backups/` (les trois dernières sont conservées) ;
6. extrait la nouvelle version par-dessus l'installation et écrit `VERSION`. Si cette étape échoue, le script remet l'installation enregistrée, relance ce qui tournait et s'arrête sur une erreur ;
7. relance ce qui tournait et attend que le serveur réponde. S'il ne répond pas sous 90 secondes, le script remet l'installation enregistrée et la relance.

Le script est la seule partie de Cadran qui se connecte à Internet, et seulement quand vous le lancez.

**Windows**
```powershell
cd C:\Cadran
.\update-cadran.ps1 -CheckOnly
.\update-cadran.ps1
```
- Si un service nommé `Cadran` existe, le script met à jour le service ; sinon il ferme le lanceur et le serveur, puis relance le lanceur s'il tournait. Fermé ainsi, le lanceur ne fait pas sa sauvegarde d'arrêt : l'instantané de `update-backups\` la remplace.
- Lancez-le depuis un PowerShell administrateur quand Cadran tourne en service. Si l'exécution de scripts est désactivée, lancez `powershell -ExecutionPolicy Bypass -File .\update-cadran.ps1`.
- Options : `-InstallDir` (par défaut : le dossier du script), `-Version`, `-Force` (réinstaller la même version), `-ServiceName`, `-Url` (par défaut : `http://localhost:<Port de launcher.json>`).

**Linux**
```bash
sudo bash /opt/cadran/update-cadran.sh --check
sudo bash /opt/cadran/update-cadran.sh
```
- Si `cadran.service` existe et que son `WorkingDirectory` est le dossier d'installation, le script arrête et relance le service et lit l'adresse du serveur dans le `--urls` de l'unité. Sinon il arrête le processus lancé depuis le dossier et affiche la commande pour le relancer.
- Options : `--dir` (par défaut : le dossier du script), `--version`, `--force`, `--service`, `--url`. `curl` doit être installé.
- Une mise à jour depuis la 1.5.0 arrêtée sur `Cannot change ownership to uid 197609` a laissé le service arrêté : l'archive 1.5.0 enregistrait les propriétaires Windows. Relancez le script : les archives à partir de la 1.5.1 ne les contiennent plus, et le script remet désormais l'installation précédente si l'extraction échoue.

**Première mise à jour depuis la 1.4.0 ou une version antérieure** : ces archives ne contiennent pas encore le script. Téléchargez-le une fois dans le dossier d'installation :
```powershell
Invoke-WebRequest https://raw.githubusercontent.com/curvecoder/Cadran/main/scripts/update-cadran.ps1 -OutFile C:\Cadran\update-cadran.ps1 -UseBasicParsing
```
```bash
sudo curl -fsSL -o /opt/cadran/update-cadran.sh https://raw.githubusercontent.com/curvecoder/Cadran/main/scripts/update-cadran.sh
```

Pour mettre à jour sans le script, suivez les étapes ci-dessous.

#### Avant toute mise à jour

1. Téléchargez la nouvelle archive et `SHA256SUMS.txt` depuis la page de la release, puis contrôlez l'archive :
   ```powershell
   (Get-FileHash .\Cadran-1.5.0-win-x64.zip -Algorithm SHA256).Hash.ToLower()
   ```
   ```bash
   sha256sum -c --ignore-missing SHA256SUMS.txt
   ```
   L'empreinte doit correspondre à la ligne de `SHA256SUMS.txt` pour ce fichier.
2. Lisez les notes de version pour repérer une étape propre à cette version.

#### Windows avec le superviseur Tray

1. Faites un clic droit sur l'icône Cadran de la zone de notification et choisissez **🚪 Quitter Cadran**. Le lanceur arrête le serveur et, si les sauvegardes automatiques sont activées, fait une sauvegarde à l'arrêt.
2. Copiez le dossier `app\data` hors du dossier d'installation, comme copie de sécurité supplémentaire.
3. Extrayez la nouvelle archive par-dessus le dossier d'installation en remplaçant les fichiers existants :
   ```powershell
   Expand-Archive -Path .\Cadran-1.5.0-win-x64.zip -DestinationPath C:\Cadran -Force
   ```
4. Lancez `Cadran.Launcher.exe`. Si les sauvegardes automatiques sont activées, il fait une sauvegarde au lancement, puis démarre le nouveau serveur.

Faites la mise à jour sous le même compte Windows qu'auparavant : la clé enregistrée est protégée par DPAPI pour ce compte. Sous un autre compte, Cadran demande la phrase secrète de la base.

#### Service Windows (NSSM)

```powershell
nssm stop Cadran
Copy-Item C:\Cadran\app\data "C:\Cadran-backup-$(Get-Date -Format yyyyMMdd)" -Recurse
Expand-Archive -Path .\Cadran-1.5.0-win-x64.zip -DestinationPath $env:TEMP\cadran-update -Force
Copy-Item "$env:TEMP\cadran-update\app\*" C:\Cadran\app -Recurse -Force
nssm start Cadran
Get-Service -Name Cadran
```

Seul le dossier `app` de l'archive est utile : le service exécute `Cadran.exe` directement, sans le lanceur.

#### Linux (service `systemd`)

```bash
sudo systemctl stop cadran.service
sudo tar -czf /var/backups/cadran-data-$(date +%Y%m%d).tar.gz -C /opt/cadran data backups
sudo tar -xzf Cadran-1.5.0-linux-x64.tar.gz -C /opt/cadran
sudo chown -R cadran:cadran /opt/cadran
sudo chmod +x /opt/cadran/Cadran
sudo systemctl start cadran.service
journalctl -u cadran.service -n 50
```

Les dossiers `data/` et `backups/` de l'archive sont vides : l'extraire par-dessus `/opt/cadran` laisse en place la base et les sauvegardes existantes. L'unité `systemd` ne change pas.

Pour une installation lancée depuis un dossier extrait (essai rapide), arrêtez `./Cadran`, extrayez la nouvelle archive dans le même dossier et relancez. La clé enregistrée se trouve dans `~/.local/share/Cadran/dbkey.dat` (ou `$XDG_DATA_HOME/Cadran/dbkey.dat`) et n'est pas touchée.

#### Revenir à la version précédente

Une base ouverte par une version plus récente peut contenir des évolutions de schéma que la version précédente ne connaît pas. Pour revenir en arrière :
1. Arrêtez Cadran (zone de notification, `nssm stop Cadran` ou `systemctl stop`).
2. Extrayez l'archive précédente de la même façon.
3. Restaurez la copie du dossier de données faite avant la mise à jour, ou l'instantané du script de mise à jour dans `update-backups/`, qui contient l'installation précédente avec sa base (un dossier sous Windows, une archive `.tar.gz` sous Linux). Sous Windows, le lanceur peut aussi restaurer une sauvegarde depuis son onglet **Sauvegardes & Restauration** avec **🔄 Restaurer la sélection**, serveur arrêté.

### 3.5. Fonctionnement Hors-Ligne & Air-Gapped
Cadran est 100 % autonome :
- L'ensemble des feuilles de style, icônes et polices (Inter, Bootstrap Icons) est hébergé localement dans `wwwroot`.
- Aucun CDN ni URL d'actif externe n'est sollicité.
- Fonctionne parfaitement dans des réseaux isolés, des homelabs privés ou des postes sécurisés déconnectés d'Internet.

---

## 4. Concepts Clés & Logique Financière

### 4.1. Date Réelle vs Date d'Imputation Budgétaire
Un problème récurrent en gestion budgétaire survient lorsque les salaires de fin de mois (ex. virés le 28 avril) faussent la trésorerie d'avril au lieu de financer les charges du mois de mai.
- **Date Réelle** : Date bancaire effective de l'opération (utilisée pour le pointage et le rapprochement).
- **Date d'Imputation Budgétaire** : Période comptable que l'écriture finance réellement. Des règles peuvent décaler automatiquement les salaires tardifs à `+1 mois` pour conserver des comparaisons budgétaires mensuelles exactes.

### 4.2. Calcul du Reste à Vivre
$$\text{Reste à Vivre} = \text{Solde Courant du Compte} - \sum \text{Charges Récurrentes en Attente jusqu'au Prochain Salaire}$$

Plutôt que d'attendre que les factures planifiées soient prélevées, Cadran provisionne dès le début du cycle budgétaire les engagements périodiques attendus.

### 4.3. Modèle de Sécurité & Accès Distant (VPN vs 2FA TOTP Non Testée)
Cadran s'appuie sur une défense à deux niveaux (cloisonnement de l'identité utilisateur et chiffrement optionnel au repos de la base SQLite avec SQLCipher).

> [!WARNING]
> **Avertissement de Sécurité Critique concernant l'Accès Distant & la 2FA TOTP** :
> L'authentification à deux facteurs TOTP par mot de passe à usage unique a été initialement implémentée dans le code avec des clés de secours hors-ligne. Toutefois, **cette fonctionnalité n'est pas testée et est programmée pour dépréciation et suppression dans une version future**.
> Il est formellement déconseillé d'exposer Cadran directement sur l'Internet public. Cadran est strictement conçu comme une application locale. Si vous souhaitez accéder à distance à votre instance Cadran en dehors de votre réseau local, vous **ne devez pas** ouvrir directement le port web sur votre routeur ; utilisez impérativement un tunnel VPN privé sécurisé tel que **WireGuard** ou Tailscale.

---

## 5. Référence Fonctionnelle

### 5.1. Syntaxe des Motifs dans les Règles
| Motif | Syntaxe | Exemple | Correspondance |
|---|---|---|---|
| **Exact** | Texte brut | `NETFLIX` | Libellé exact `NETFLIX` |
| **Jokers préfixe/suffixe** | `*` ou `%` | `*AMAZON*` | Toute écriture contenant `AMAZON` |
| **Caractère unique** | `?` | `TAXI ?` | `TAXI 1`, `TAXI A` |
| **Expression régulière** | `^regex$` | `^(UBER\|BOLT)\s*COURSE` | Libellés commençant par `UBER COURSE` ou `BOLT COURSE` |

### 5.2. Formats d'Import Pris en Charge
- **OFX 1.x / 2.x & QFX** : Prise en charge intégrale des balises `<STMTTRN>`, `<FITID>`, `<TRNAMT>`, `<NAME>`, `<MEMO>`.
- **CSV** : Profils de mappage flexibles acceptant les délimiteurs personnalisés (`;`, `,`, `\t`), les formats de dates (`dd/MM/yyyy`, `yyyy-MM-dd`, `MM/dd/yyyy`) et les notations décimales (`.` ou `,`).
