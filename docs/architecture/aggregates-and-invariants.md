# Agregaty, Obiekty Wartości i Silnie Typowane Identyfikatory

Dokument opisuje model domenowy systemu biblioteki (**LibraryHub**), opracowany na podstawie tablicy Event Storming (Lab 1) w celu eliminacji antywzorca *Primitive Obsession*.

## 1. Obiekty Wartości (Value Objects)

| Nazwa (Ubiquitous Language) | Składowe atrybuty i typy | Twarde reguły samowalidacji (przy tworzeniu) | Operacja domenowa (niemutowalność) |
| :--- | :--- | :--- | :--- |
| **`Isbn`** | `string Value` | Odrzuca wartość `null`, pusty ciąg znaków lub białe znaki. Po usunięciu myślników i spacji długość musi wynosić dokładnie 10 lub 13 znaków; wszystkie znaki (poza ewentualnym `X` na końcu ISBN-10) muszą być cyframi oraz musi zgadzać się suma kontrolna ISBN-10/ISBN-13. | `FormatWithHyphens()` – zwraca nowy sformatowany obiekt lub reprezentację tekstową bez modyfikacji istniejącej instancji. |
| **`Money`** | `decimal Amount`<br>`string Currency` | Odrzuca kwotę mniejszą od zera (`Amount < 0`) dla podstawowej kwoty kary/opłaty. `Currency` nie może być puste i musi być 3-literowym kodem ISO (np. `PLN`, `EUR`). Kwota jest zaokrąglana do 2 miejsc po przecinku. | `Add(Money other)` – zwraca nową instancję `Money` z sumą kwot (rzuca wyjątek przy próbie dodania różnych walut).<br>`Multiply(int days)` – zwraca nową instancję `Money` przemnożoną przez liczbę dni opóźnienia. |
| **`LoanPeriod`** | `DateTime StartDate`<br>`DateTime DueDate` | Odrzuca przypadek, gdy `DueDate <= StartDate` (termin zwrotu musi być późniejszy niż data wypożyczenia) oraz gdy okres wypożyczenia przekracza maksymalny dopuszczalny limit (np. 90 dni). | `ExtendByDays(int days)` – zwraca nową instancję `LoanPeriod` z przesuniętym `DueDate` o podaną liczbę dni (rzuca wyjątek, jeśli `days <= 0`). |
| **`LibraryCardNumber`** | `string Number` | Odrzuca wartość `null`, pusty ciąg lub format niezgodny ze wzorcem karty bibliotecznej (np. musi zaczynać się od prefiksu `LIB-` i zawierać dokładnie 8 cyfr po myślniku). | `Normalize()` – zwraca nową instancję `LibraryCardNumber` ze znormalizowaną wielkością liter i usuniętymi zbędnymi spacjami. |
| **`PenaltyRate`** | `decimal DailyAmount`<br>`string Currency` | Odrzuca stawkę dzienną mniejszą lub równą zero (`DailyAmount <= 0`) oraz pusty lub niepoprawny kod waluty. | `CalculateForDays(int overdueDays)` – zwraca nowy obiekt `Money` reprezentujący łączną karę za wskazaną liczbę dni opóźnienia. |

---

## 2. Silnie typowane identyfikatory encji (Strongly-Typed IDs)

Aby zapobiec pomyleniu kolejności argumentów typu `Guid` podczas wywoływania metod domenowych i aplikacyjnych, główne encje oraz agregaty używają dedykowanych typów identyfikatorów (np. `readonly record struct`):

* **`CatalogItemId(Guid Value)`** – identyfikator pozycji w katalogu (*PozycjaKatalogu*).
* **`BookCopyId(Guid Value)`** – identyfikator fizycznego egzemplarza książki (*Egzemplarz*).
* **`ReaderId(Guid Value)`** – identyfikator czytelnika (*Czytelnik*).
* **`LoanId(Guid Value)`** – identyfikator wypożyczenia (*Wypożyczenie*).
* **`ReservationId(Guid Value)`** – identyfikator rezerwacji egzemplarza.
* **`FineId(Guid Value)`** – identyfikator naliczonej kary za przetrzymanie (*Kara*).