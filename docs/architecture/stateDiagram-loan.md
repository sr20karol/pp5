# Maszyna Stanów Agregatu Wypożyczenia (`Loan`)

Dokument opisuje cykl życia agregatu **`Loan`** (*Wypożyczenie*) w kontekście wypożyczeń i rezerwacji systemu **LibraryHub**, wraz z katalogiem niezmienników biznesowych, scenariuszami testowymi *Given–When–Then* oraz zastosowaniem wzorca projektowego GoF.

## 1. Diagram maszyny stanów (`stateDiagram-v2`)

```mermaid
stateDiagram-v2
    [*] --> Active : CreateLoan [egzemplarz dostępny, brak blokady czytelnika]

    Active --> Extended : ExtendLoan [brak rezerwacji innego czytelnika, limit przedłużeń nieprzekroczony]
    Extended --> Extended : ExtendLoan [brak rezerwacji innego czytelnika, limit przedłużeń nieprzekroczony]

    Active --> Overdue : MarkAsOverdue [bieżąca data > DueDate]
    Extended --> Overdue : MarkAsOverdue [bieżąca data > DueDate]

    Active --> Returned : ReturnBook [wypożyczenie aktywne]
    Extended --> Returned : ReturnBook [wypożyczenie przedłużone]
    Overdue --> Returned : ReturnBook [zwrot po terminie, naliczono karę]

    Active --> Lost : ReportLost [zgłoszono zagubienie]
    Extended --> Lost : ReportLost [zgłoszono zagubienie]
    Overdue --> Lost : ReportLost [zgłoszono zagubienie lub przekroczono max czas]

    Returned --> [*]
    Lost --> [*]

    note right of Overdue
        Operacje zakazane:
        - ExtendLoan (nie można przedłużyć przeterminowanego wypożyczenia)
    end note

    note right of Returned
        Operacje zakazane:
        - ExtendLoan (wypożyczenie zakończone)
        - MarkAsOverdue (wypożyczenie zakończone)
        - ReportLost (egzemplarz został już zwrócony)
    end note
```

---

## 2. Katalog niezmienników biznesowych

| Agregat | Dokładna reguła biznesowa (Inwariant) | Wyjątek domenowy |
| :--- | :--- | :--- |
| **`Loan`** | Nie można przedłużyć wypożyczenia, które znajduje się w stanie `Overdue` (przeterminowane) – czytelnik musi najpierw zwrócić egzemplarz. | `OverdueLoanCannotBeExtendedException` |
| **`Loan`** | Nie można przedłużyć wypożyczenia, jeśli na dany egzemplarz oczekuje aktywna rezerwacja innego czytelnika lub wykorzystano maksymalny limit przedłużeń (2 razy). | `LoanExtensionNotAllowedException` |
| **`Loan`** | Zakończone wypożyczenie (`Returned` lub `Lost`) jest niemodyfikowalne – każda próba zmiany jego stanu lub ponownego zwrotu musi zostać odrzucona. | `LoanAlreadyClosedException` |
| **`Loan` / `Reader`** | Czytelnik z zablokowanym kontem (np. z powodu nieopłaconych kar) lub przekroczonym limitem aktywnych wypożyczeń (max 5) nie może wypożyczyć kolejnego egzemplarza. | `ReaderBorrowingBlockedException` |
| **`BookCopy`** | Ten sam fizyczny egzemplarz nie może być jednocześnie przypisany do więcej niż jednego aktywnego wypożyczenia (`Active`, `Extended`, `Overdue`). | `BookCopyAlreadyBorrowedException` |

---

## 3. Specyfikacja testowa TDD (Given – When – Then)

### Scenariusz 1 (Pozytywny): Wydanie nowego wypożyczenia
* **Given:** Egzemplarz `BookCopyId` ma status dostępnego, czytelnik `ReaderId` nie ma blokady konta i posiada 2 aktywne wypożyczenia (limit wynosi 5).
* **When:** Wywołana zostaje komenda `CreateLoan` z poprawnym okresem `LoanPeriod`.
* **Then:** Agregat `Loan` zostaje utworzony w stanie `Active` oraz emitowane jest zdarzenie domenowe `LoanIssued`.

### Scenariusz 2 (Pozytywny): Przedłużenie aktywnego wypożyczenia
* **Given:** Wypożyczenie `LoanId` jest w stanie `Active`, nie ma oczekujących rezerwacji innych czytelników na ten egzemplarz, a liczba dotychczasowych przedłużeń wynosi 0.
* **When:** Wywołana zostaje komenda `ExtendLoan(7 dni)`.
* **Then:** Agregat `Loan` przechodzi w stan `Extended`, `DueDate` w `LoanPeriod` przesuwa się o 7 dni oraz emitowane jest zdarzenie `LoanExtended`.

### Scenariusz 3 (Negatywny): Próba przedłużenia przeterminowanego wypożyczenia
* **Given:** Wypożyczenie `LoanId` znajduje się w stanie `Overdue` (minął termin zwrotu).
* **When:** Czytelnik lub bibliotekarz wywołuje komendę `ExtendLoan(7 dni)`.
* **Then:** Operacja zostaje odrzucona wyjątkiem `OverdueLoanCannotBeExtendedException`, stan pozostaje `Overdue`, a zdarzenie `LoanExtended` nie jest emitowane.

### Scenariusz 4 (Negatywny): Próba ponownego zwrotu zakończonego wypożyczenia
* **Given:** Wypożyczenie `LoanId` znajduje się już w stanie `Returned`.
* **When:** Wywołana zostaje komenda `ReturnBook`.
* **Then:** Operacja zostaje odrzucona wyjątkiem `LoanAlreadyClosedException`, a stan agregatu nie ulega zmianie.

---

## 4. Zastosowany wzorzec projektowy (GoF): **State** (Stan)

* **Cel zastosowania:** Odseparowanie reguł biznesowych i dozwolonych przejść dla każdego etapu cyklu życia agregatu `Loan` (`Active`, `Extended`, `Overdue`, `Returned`, `Lost`) bez rozbudowanych instrukcji `if / switch`.
* **Kontrakt interfejsu w C#:**

```csharp
public interface ILoanState
{
    LoanStatus Status { get; }

    ILoanState Extend(Loan loan, int days, bool hasPendingReservation);
    ILoanState MarkAsOverdue(Loan loan, DateTime currentDate);
    ILoanState Return(Loan loan, DateTime returnDate);
    ILoanState ReportLost(Loan loan);
}
```