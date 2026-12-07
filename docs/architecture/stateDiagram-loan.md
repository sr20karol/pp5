# Maszyna Stanów Agregatu Wypożyczenia (`Loan`)

Dokument opisuje cykl życia agregatu **`Loan`** (*Wypożyczenie*) w kontekście wypożyczeń i rezerwacji systemu **LibraryHub**, wraz z niezmiennikami, scenariuszami *Given-When-Then* oraz zastosowaniem wzorca projektowego GoF.

## 1. Diagram maszyny stanów (`stateDiagram-v2`)

```mermaid
stateDiagram-v2
    [*] --> Active : CreateLoan (Wydaj egzemplarz)

    Active --> Extended : ExtendLoan (Przedłuż termin zwrotu)
    Extended --> Extended : ExtendLoan (Kolejne przedłużenie, jeśli dozwolone)

    Active --> Overdue : MarkAsOverdue (Przekroczono termin zwrotu)
    Extended --> Overdue : MarkAsOverdue (Przekroczono termin zwrotu)

    Active --> Returned : ReturnBook (Zwróć egzemplarz)
    Extended --> Returned : ReturnBook (Zwróć egzemplarz)
    Overdue --> Returned : ReturnBook (Zwróć egzemplarz po terminie)

    Active --> Lost : ReportLost (Zgłoś zagubienie / niezwrot)
    Extended --> Lost : ReportLost (Zgłoś zagubienie / niezwrot)
    Overdue --> Lost : ReportLost (Zgłoś zagubienie / niezwrot)

    Returned --> [*]
    Lost --> [*]
```

---

## 2. Stany i przejścia (Transitions)

| Stan źródłowy | Komenda / Zdarzenie wyzwalające | Warunek (Guard / Inwariant) | Stan docelowy | Zdarzenie domenowe |
| :--- | :--- | :--- | :--- | :--- |
| *(brak – utworzenie)* | `CreateLoan` | Egzemplarz jest dostępny, czytelnik ma aktywne konto, brak blokady i nie przekroczono limitu wypożyczeń | `Active` | `LoanIssued` (*Wydano wypożyczenie*) |
| `Active` / `Extended` | `ExtendLoan` | Brak aktywnej rezerwacji innego czytelnika na ten egzemplarz, wypożyczenie nie jest przeterminowane i nie wykorzystano limitu przedłużeń (np. max 2) | `Extended` | `LoanExtended` (*Przedłużono termin zwrotu*) |
| `Active` / `Extended` | `MarkAsOverdue` | Bieżąca data przekroczyła `DueDate` z obiektu `LoanPeriod` | `Overdue` | `LoanOverdue` (*Przekroczono termin zwrotu*) |
| `Active` / `Extended` / `Overdue` | `ReturnBook` | Wypożyczenie nie zostało jeszcze zakończone (`Returned` / `Lost`) | `Returned` | `BookReturned` (*Zwrócono egzemplarz*) |
| `Active` / `Extended` / `Overdue` | `ReportLost` | Egzemplarz nie został zwrócony w wymaganym czasie lub zgłoszono jego trwałe zagubienie | `Lost` | `BookReportedLost` (*Zgłoszono zagubienie egzemplarza*) |

---

## 3. Twarde niezmienniki agregatu `Loan` (Invariants)

1. **Spójność okresu wypożyczenia (`LoanPeriod`):** `DueDate` musi być zawsze późniejsze niż `StartDate`, a długość okresu nie może przekraczać dopuszczalnego limitu.
2. **Zakaz modyfikacji zakończonego wypożyczenia:** Po przejściu w stan `Returned` lub `Lost` nie można już przedłużać wypożyczenia ani oznaczać go ponownie jako przeterminowane.
3. **Zakaz przedłużania przeterminowanego wypożyczenia:** W stanie `Overdue` operacja `ExtendLoan` jest odrzucana – egzemplarz należy zwrócić i ewentualnie uregulować naliczoną karę.
4. **Respektowanie rezerwacji:** Przedłużenie terminu zwrotu jest niedozwolone, jeśli na dany egzemplarz oczekuje inna ważna rezerwacja.
5. **Silnie typowane identyfikatory:** Agregat operuje na `LoanId`, `BookCopyId` oraz `ReaderId` zamiast surowych typów `Guid` lub `int`.

---

## 4. Scenariusze testowe (Given – When – Then)

### Scenariusz 1: Poprawne wydanie wypożyczenia (`Happy Path`)
* **Given:** Egzemplarz `BookCopyId` ma status dostępnego, czytelnik `ReaderId` ma aktywne konto bez blokady i posiada 1 aktywne wypożyczenie (przy limicie 5).
* **When:** Bibliotekarz wywołuje komendę `CreateLoan` z poprawnym `LoanPeriod`.
* **Then:** Tworzony jest agregat `Loan` w stanie `Active` oraz emitowane jest zdarzenie `LoanIssued`.

### Scenariusz 2: Odrzucenie przedłużenia z powodu przetrzymania
* **Given:** Istnieje wypożyczenie `LoanId` w stanie `Overdue` (minął termin zwrotu).
* **When:** Czytelnik lub bibliotekarz próbuje wywołać `ExtendLoan`.
* **Then:** Operacja zostaje odrzucona wyjątkiem domenowym, stan pozostaje `Overdue`, a zdarzenie `LoanExtended` nie powstaje.

### Scenariusz 3: Zwrot egzemplarza po terminie
* **Given:** Wypożyczenie `LoanId` znajduje się w stanie `Overdue` z opóźnieniem 4 dni.
* **When:** Wywołana zostaje komenda `ReturnBook`.
* **Then:** Agregat przechodzi w stan `Returned`, emitowane jest zdarzenie `BookReturned`, a polityka rozliczeń może uruchomić naliczenie kary za pomocą `PenaltyRate` i `Money`.

---

## 5. Zastosowany wzorzec projektowy (GoF): **State** (Stan)

* **Kontekst zastosowania:** Zachowanie operacji na wypożyczeniu (np. `Extend`, `Return`, `MarkOverdue`) zależy od bieżącego stanu cyklu życia (`Active`, `Extended`, `Overdue`, `Returned`, `Lost`).
* **Korzyść w projekcie:** Zamiast rozbudowanych instrukcji `if / switch` sprawdzających status w wielu miejscach, reguły przejść i niedozwolone akcje dla danego etapu są odseparowane i czytelne, co ułatwia utrzymanie i pisanie testów jednostkowych w `xUnit`.