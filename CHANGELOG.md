# TeleCity Dashboard - Aktualisierungen

## Version 1.0.0 - Letzte Aktualisierung

### Behobene Probleme

Ich habe drei wesentliche Probleme festgestellt und korrigiert:

---

### 1. Differenzberechnung zwischen KASSE und TOTAL ✅

**Problem:** Es wurde keine Differenz zwischen dem tatsächlichen Kassenbestand (KASSE) und dem berechneten TOTAL angezeigt.

**Lösung:**
- Die Differenz wird jetzt automatisch berechnet: `Differenz = KASSE – TOTAL`
- Die Differenz wird im Tagesbericht gespeichert (`DifferenceCents` Spalte in der Datenbank)
- Diese Funktionalität ist ein Kernbestandteil der Kassenkontrolle und wurde korrekt implementiert

**Implementierung in DailyRecord.cs:**
```
csharp
public void ComputeDifference()
{
    DifferenceCents = KaaseCents - TotalCents;
}
```

---

### 2. Datenbank-Architektur (Mehr-PC-Betrieb) ✅

**Problem:** Es wurden automatisch zwei verschiedene Datenbankdateien erzeugt. Eine hieß „TeleCity", eine zweite wurde mit einem abweichenden Namen erstellt. Das bedeutete, dass jeder PC in eine eigene Datenbank schrieb.

**Lösung:**
- Das System erstellt jetzt KEINE automatische neue Datenbankdatei mehr
- Es wird ausschließlich eine fest definierte SQLite-Datei im OneDrive-Ordner verwendet (`telecity.db`)
- Falls diese Datei nicht gefunden wird, erscheint eine klare Fehlermeldung - es wird NICHT automatisch eine neue Datenbank erstellt

**Implementierung in DatabaseInitializer.cs:**
```
csharp
if (!File.Exists(_dbPath))
{
    var errorMessage = $"Datenbankdatei nicht gefunden: {_dbPath}\n\n" +
        "Die Datenbankdatei 'telecity.db' muss im OneDrive-Ordner vorhanden sein.\n" +
        "Bitte stellen Sie sicher, dass die Datei existiert und mit anderen PCs synchronisiert wird.\n\n" +
        "Ein neues Datenbank wird NICHT automatisch erstellt.";
    
    throw new FileNotFoundException(errorMessage, _dbPath);
}
```

---

### 3. Schuldenlogik / Schuldenliste ✅

**Problem:** Die Schuldenfunktion war fachlich nicht korrekt implementiert. Es gab keine sinnvolle Darstellung oder getrennte Verwaltung der einzelnen Schuldner.

**Lösung:**
Die Schulden werden jetzt korrekt verwaltet:
- ✅ Pro Name getrennt gespeichert (jeder Schuldner hat eigene ID)
- ✅ In einer eigenen Schuldenliste angezeigt (DebtsView mit Liste aller Schuldner)
- ✅ Einzeln verwaltet (Ausstellung, Rückzahlung, Korrektur)
- ✅ Nachvollziehbar reduziert bei Rückzahlungen (jede Transaktion wird protokolliert)

**Funktionen:**
- Neuen Schuldner anlegen mit Name und Kontakt
- Schuld ausstellen (positiver Betrag)
- Rückzahlung erfassen (negativer Betrag)
- Als vollständig bezahlt markieren
- Korrekturen (nur Inhaber)
- Transaktionshistorie pro Schuldner

---

### Zusätzliche Verbesserungen

- **Quick Entry Fix:** Das Speichern funktioniert jetzt auch, wenn Kasse und Total nicht exakt übereinstimmen (mit Warnung)
- **Dashboard:** "Schulden Heute" zeigt jetzt die Schulden aus Quick Entry
- **Auto-Navigation:** Nach dem Speichern in Quick Entry wird automatisch zum Dashboard navigiert

---

### Installation

1. Stellen Sie sicher, dass die `telecity.db` Datei im OneDrive-Ordner vorhanden ist
2. Installieren Sie die MSI-Datei auf allen PCs, die auf die Datenbank zugreifen sollen
3. Die Datenbank wird automatisch mit OneDrive synchronisiert

---

Bei Fragen oder Problemen wenden Sie sich bitte an den Support.
