# TeleCity Dashboard – Kundenanleitung

Herzlich willkommen! Diese Anleitung hilft Ihnen bei der Einrichtung und Nutzung des TeleCity Dashboards.

---

## 📦 Gelieferte Leistungen

| Leistung | Beschreibung |
|----------|---------------|
| **TeleCity Desktop-App** | Windows-Desktopanwendung für Geschäftsverwaltung |
| **SQLite Datenbank** | Lokale Datenbank mit OneDrive-Synchronisation |
| **Excel-Export** | Export Ihrer Daten in Excel-Format |
| **PDF-Export** | Export Ihrer Daten als PDF-Dokumente |
| **Automatische Sicherung** | Tägliche Backups in Ihrem OneDrive-Ordner |
| **Mehrbenutzer-Unterstützung** | Mehrere PCs können gleichzeitig auf dieselben Daten zugreifen |

---

## 🖥️ Systemanforderungen

- **Betriebssystem:** Windows 10 oder Windows 11 (64-Bit)
- **OneDrive:** OneDrive (Personal oder Business) muss installiert und synchronisiert sein
- **.NET 8 Runtime:** Wird automatisch vom Installer installiert

---

## 📥 Installation

### Schritt 1: Installer herunterladen
Laden Sie die Datei `TeleCityDashboardSetup.msi` herunter.

### Schritt 2: Installer ausführen
Doppelklicken Sie auf die `.msi` Datei und folgen Sie den Anweisungen auf dem Bildschirm.

### Schritt 3: OneDrive-Ordner auswählen
Bei der ersten Ausführung werden Sie aufgefordert, Ihren OneDrive-Ordner auszuwählen, in dem die Datenbank gespeichert werden soll.

> **WICHTIG:** Alle PCs, die Sie nutzen möchten, müssen denselben OneDrive-Ordner auswählen!

---

## 🔐 Anmeldung

Nach der Installation melden Sie sich mit folgenden Zugangsdaten an:

| Feld | Wert |
|------|------|
| **Benutzername** | `owner` |
| **Passwort** | `123456` |

> ⚠️ **Sicherheitshinweis:** Wir empfehlen, das Passwort nach der ersten Anmeldung zu ändern! (Gehen Sie zu Einstellungen → Benutzer)

---

## ☁️ Einrichten der Datenbank mit OneDrive

### Warum OneDrive?
Ihre Daten werden automatisch mit OneDrive synchronisiert. So können Sie von mehreren PCs darauf zugreifen.

### Schritte:

1. **OneDrive starten**
   - Stellen Sie sicher, dass OneDrive auf Ihrem PC läuft und synchronisiert ist
   - Erstellen Sie einen neuen Ordner in OneDrive, z.B. `TeleCityDaten`

2. **Anwendung starten**
   - Starten Sie das TeleCity Dashboard
   - Der Einrichtungsassistent öffnet sich automatisch

3. **OneDrive-Ordner auswählen**
   - Klicken Sie auf "Durchsuchen"
   - Navigieren Sie zu Ihrem OneDrive-Ordner (z.B. `OneDrive - Persönlich\TeleCityDaten`)
   - Bestätigen Sie mit OK

4. **Datenbank wird erstellt**
   - Die Anwendung erstellt automatisch die Datenbank `telecity.db` in diesem Ordner

---

## 📊 Erste Schritte nach der Anmeldung

1. **Dashboard** – Übersicht über alle Funktionen
2. **Schnelleingabe** – Schnellerfassung von täglichen Einträgen
3. **Debitoren** – Verwaltung Ihrer Schuldner
4. **Fonds** – Verwaltung Ihrer Fondskonten
5. **Tagesberichte** – Übersicht aller Tage

---

## 💾 Datensicherung

Die Anwendung erstellt automatisch täglich Sicherheitskopien:
- **Speicherort:** `[Ihr OneDrive-Ordner]\Backups\`
- **Aufbewahrung:** 30 Tage (konfigurierbar)

---

## 🔧 Mehr PCs verbinden

So nutzen Sie die Anwendung auf mehreren PCs:

1. Installieren Sie das TeleCity Dashboard auf jedem PC
2. Starten Sie die Anwendung auf jedem PC
3. Wählen Sie bei der Ersteinrichtung **denselben OneDrive-Ordner**
4. Die Daten werden automatisch synchronisiert

---

## ❓ Häufige Fragen

**F: Was tun bei "Datenbank gesperrt" Meldung?**
A: Ein anderer Benutzer bearbeitet gerade die Daten. Warten Sie kurz oder schließen Sie die Anwendung auf dem anderen PC.

**F: Wie ändere ich mein Passwort?**
A: Gehen Sie zu Einstellungen → Benutzer → Passwort ändern

**F: Wo finde ich die exportierten Dateien?**
A: Im Ordner `[OneDrive]\Exports\`

**F: Was tun bei Problemen?**
A: Prüfen Sie die Log-Dateien unter `%AppData%\TeleCityDashboard\logs\`

---

## 📞 Support

Bei Fragen oder Problemen wenden Sie sich bitte an uns.

---

**Vielen Dank für Ihr Vertrauen in TeleCity!**
