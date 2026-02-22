# TeleCity Dashboard – Benutzerhandbuch

*Schritt-für-Schritt-Anleitung für Inhaber und Mitarbeiter*

---

## 1. Installation auf einem neuen PC

1. Stellen Sie sicher, dass **OneDrive** auf diesem PC installiert, angemeldet und synchronisiert ist.
2. Führen Sie `TeleCityDashboardSetup.msi` aus und folgen Sie dem Installationsassistenten.
3. Nach der Installation erscheint auf dem Desktop und im Startmenü eine Verknüpfung zu **TeleCity Dashboard**.

---

## 2. Ersteinrichtung (Erster Start)

Beim ersten Start öffnet sich automatisch der **Einrichtungsassistent**:

### Schritt 1 – OneDrive-Ordner auswählen

- Klicken Sie auf **📁 Durchsuchen**.
- Wählen Sie den gemeinsamen **OneDrive-Ordner**, der auf allen PCs synchronisiert ist.
  > ⚠️ **Wichtig:** Alle PCs müssen **denselben** Ordner verwenden, damit sie dieselbe Datenbank teilen.
- Ein grünes Häkchen ✅ bestätigt, dass ein OneDrive-Ordner erkannt wurde.

### Schritt 2 – Inhaber-Konto anlegen

- Geben Sie einen **Benutzernamen** und ein **Passwort** (mind. 6 Zeichen) ein.
- Bestätigen Sie das Passwort.
- Klicken Sie auf **✅ Einrichtung abschließen**.

> **Hinweis:** Falls auf dem gewählten OneDrive-Ordner bereits eine Datenbank existiert (z.B. beim zweiten PC), wird das Inhaber-Konto übersprungen und Sie können sich mit den vorhandenen Zugangsdaten anmelden.

---

## 3. Täglicher Workflow – Mitarbeiter

### Tagesdaten eingeben

1. Melden Sie sich an.
2. Klicken Sie im Menü auf **✏️ Schnelleingabe** oder auf dem Dashboard auf **✏️ Schnelleingabe**.
3. Wählen Sie das **Datum** (Standard: heute).
4. Füllen Sie alle relevanten Felder aus:
   - **Demcom +/-**, **ATG +/-**, **Western Union**, **MoneyGram**, **RIA**, **Sonstige**, **Telfaz/TV**
   - **Ausgaben** (allgemeine Ausgaben)
   - **Schulden** (heute ausgestellter Schuldbetrag)
   - **Schuldner & Info** (Name/Notiz zum Schuldner)
   - **EC-Zahlungen**
   - **KAASE** (aktueller Kassenbestand – wird nicht in die TOTAL-Berechnung einbezogen)
5. Die **TOTAL-Vorschau** aktualisiert sich automatisch.
6. Klicken Sie auf **💾 Speichern**.

> ⚠️ **Erinnerung:** *Bitte vergiss nicht, einen Kassenbericht zu machen!*

**Schulden im Schuldenmodul:**
- Wenn Sie einen Schuldbetrag im Tagesdateneintrag angegeben haben, erfassen Sie die Schuld zusätzlich im Schuldenmodul unter **💰 Schulden** → Schuldner auswählen → **📤 Schuld ausstellen**.

---

## 4. Workflow – Inhaber

### Übersicht prüfen

1. Das **📊 Dashboard** zeigt den heutigen Tages-TOTAL und den Monats-TOTAL auf einen Blick.
2. Unter **📅 Tagesberichte** können Sie alle Einträge eines Monats einsehen und gefiltert nach Jahr/Monat laden.

### Excel und PDF exportieren

Auf dem Dashboard oder in den Tagesberichten:
- Klicken Sie auf **📊 Excel exportieren** oder **📄 PDF exportieren**.
- Die Datei wird automatisch gespeichert unter:
  `[OneDrive-Ordner]\Exports\JJJJ\MM\TeleCity_JJJJ-MM.xlsx`

### Schulden verwalten

1. Öffnen Sie **💰 Schulden**.
2. Linke Seite: Liste aller Schuldner mit aktuellem Saldo.
3. **Neuen Schuldner anlegen:** Klicken Sie auf **➕ Neuen Schuldner anlegen**, geben Sie Name und Kontakt ein.
4. Schuldner auswählen, dann:
   - **📤 Schuld ausstellen**: Neuen Schuldbetrag buchen.
   - **📥 Rückzahlung**: Teilrückzahlung erfassen.
   - **✅ Vollständig bezahlt**: Gesamte Schuld auf null setzen (keine Daten werden gelöscht).
   - **✏️ Korrektur** (nur Inhaber): Fehlkorrekturen vornehmen.

### Kundenfonds verwalten

1. Öffnen Sie **🏦 Kundenfonds** (nur Inhaber kann bearbeiten; Mitarbeiter sehen nur).
2. Neues Konto anlegen → **📥 Empfangen** oder **📤 Zurückgegeben** buchen.
3. Aktueller Saldo wird live angezeigt.

### Benutzer verwalten

1. Öffnen Sie **👤 Benutzer** (nur Inhaber).
2. Neuen Benutzer anlegen oder bestehende Benutzer aktivieren/deaktivieren.
3. Passwort zurücksetzen: Klicken Sie auf **🔑 PW ändern**.

### Protokoll einsehen

1. Öffnen Sie **📋 Protokoll** (nur Inhaber).
2. Filtern Sie nach Datum, Benutzer oder Aktion.
3. Alle Aktionen – Anmeldungen, Einträge, Exporte, Sicherungen – werden revisionssicher protokolliert.

---

## 5. Daten aus Excel importieren

(Nur für Inhaber – einmalige Datenmigration aus altem Excel-Workflow)

1. Öffnen Sie **📥 Importieren**.
2. Wählen Sie die Excel-Datei (`.xlsx` oder `.xlsm`).
3. Klicken Sie auf **🔍 Vorschau laden** – die erkannten Daten werden angezeigt.
4. Prüfen Sie die Vorschau sorgfältig.
5. Klicken Sie auf **✅ Importieren bestätigen**.
6. Vorhandene Einträge für dasselbe Datum werden als "Corrected" (historischer Stand) markiert.

---

## 6. Sicherung und Wiederherstellung

### Automatische Sicherungen

Vor **jeder Schreiboperation** erstellt die Anwendung automatisch eine Sicherungskopie der Datenbank:
`[OneDrive-Ordner]\Backups\JJJJ-MM-TT_HH-mm-ss\telecity.db`

### Manuelle Sicherung

1. Öffnen Sie **💾 Sicherung** (nur Inhaber).
2. Klicken Sie auf **💾 Manuelle Sicherung erstellen**.

### Wiederherstellen

1. Öffnen Sie **💾 Sicherung**.
2. Wählen Sie eine Sicherung aus der Liste.
3. Klicken Sie auf **🔄 Ausgewähltes Backup wiederherstellen**.
4. ⚠️ **Achtung:** Alle Daten nach dem Sicherungszeitpunkt gehen verloren!
5. Nach der Wiederherstellung muss die Anwendung **neu gestartet** werden.

---

## 7. Was bedeutet "Datenbanksperre"?

Wenn zwei PCs gleichzeitig versuchen zu schreiben, zeigt die Anwendung:
> *"Datenbanksperre konnte nicht erworben werden. Möglicherweise schreibt gerade ein anderer PC."*

**Was tun?**
- Kurz warten (5–10 Sekunden) und die Aktion erneut versuchen.
- Stellen Sie sicher, dass der andere PC seine Schreibaktion abgeschlossen hat.
- Falls die Sperre "eingefroren" ist (anderer PC abgestürzt), wartet die Anwendung automatisch bis zur Stale-Lock-Timeout-Zeit (Standard: 30 Sekunden) und entsperrt dann automatisch.

---

## 8. Was tun bei Datenbankkorruption?

Falls beim Start die Meldung erscheint:
> *"WARNUNG: Datenbankintegritätsprüfung fehlgeschlagen"*

**Schreibzugriff ist gesperrt.** Vorgehen:

1. Öffnen Sie **💾 Sicherung**.
2. Wählen Sie die letzte **funktionsfähige Sicherung** aus der Liste.
3. Klicken Sie auf **🔄 Ausgewähltes Backup wiederherstellen**.
4. Starten Sie die Anwendung neu.
5. Informieren Sie alle anderen Benutzer, die Anwendung neu zu starten.

---

## 9. Bewährte Praktiken

| ✅ Empfohlen | ❌ Vermeiden |
|---|---|
| OneDrive immer online lassen und synchronisieren | OneDrive pausieren während der Arbeit |
| Immer eine Person gleichzeitig schreibt | Gleichzeitig auf mehreren PCs neue Daten eingeben |
| Regelmäßige manuelle Sicherungen erstellen | Die Datei `telecity.db` manuell öffnen oder bearbeiten |
| Nach dem Export die Excel-Datei nur lesen | Daten direkt in der exportierten Excel-Datei ändern |
| Die Anwendung ordentlich schließen | PC einfach herunterfahren während Eingaben laufen |
| Regelmäßige Passwortänderungen | Passwörter weitergeben |

---

## 10. Häufig gestellte Fragen (FAQ)

**F: Kann ich die Anwendung auf 3 PCs gleichzeitig öffnen?**
A: Ja, aber nur ein PC gleichzeitig sollte schreiben. Das Lesen (Dashboard, Berichte) ist auf allen PCs gleichzeitig möglich.

**F: Was passiert, wenn OneDrive nicht synchronisiert ist?**
A: Die Anwendung kann die Datenbank dann nicht öffnen. Stellen Sie sicher, dass OneDrive online ist und synchronisiert hat, bevor Sie die Anwendung starten.

**F: Wie oft werden Sicherungen erstellt?**
A: Automatisch vor jeder Schreiboperation. Bei intensiver Nutzung können das viele Sicherungen täglich sein. Alte Sicherungen werden nach der konfigurierten Aufbewahrungszeit (Standard: 30 Tage) automatisch gelöscht.

**F: Wie ändere ich meinen OneDrive-Ordner nachträglich?**
A: Gehen Sie zu **⚙️ Einstellungen**, wählen Sie einen neuen Ordner und speichern Sie. Danach ist ein Neustart erforderlich. Kopieren Sie vorher die `telecity.db` in den neuen Ordner!

**F: Die Anwendung reagiert nicht – was tun?**
A: Falls ein Speichervorgang hängt, warten Sie 30 Sekunden. Wenn dann immer noch keine Reaktion erfolgt, schließen Sie die Anwendung über den Task-Manager und starten Sie sie neu. Die letzte automatische Sicherung kann wiederhergestellt werden.
