## 1. Întrebarea

**Întrebarea #6:** Ce strategie de încărcare EF Core scalează la 10.000 de cărți? (Măsură: timpul de execuție în milisecunde și numărul de interogări SQL, pe setul de date `carti_10000.csv` — 10.040 de cărți totale în baza de date).

Configurațiile comparate:
- **C1 (referință comună):** Eager loading clasic cu `.Include(b => b.Author).Include(b => b.Genre).Include(b => b.Orders)`
- **C2 (variantă propusă):** Eager loading cu împărțirea interogărilor `.Include(b => b.Author).Include(b => b.Genre).Include(b => b.Orders).AsSplitQuery()`
- **C3 (variantă propusă):** Proiecție directă în DTO (`.Select(b => new BookListItem(...))`) combinată cu `.AsNoTracking()`

## 2. Rezultatele

| Configurația | Rezultate |
| - | - |
| C1 (`Include`) | `1685 ms` · `1` interogare SQL (`10.040` rânduri) |
| C2 (`Include` + `AsSplitQuery`) | `1379 ms` · `2` interogări SQL (`10.040` rânduri) |
| C3 (Proiecție `Select` + `AsNoTracking`) | `209 ms` · `1` interogare SQL (`10.040` rânduri) |


## 3. Concluzia și implementarea

- **Configurația aleasă:** **C3 — Proiecție `Select` + `AsNoTracking()`** · **de ce:** Este de **~8 ori mai rapidă** decât C1 (`209 ms` față de `1685 ms`) și de **~6,6 ori mai rapidă** decât C2 (`1379 ms`), executând **1 singură interogare SQL**. Spre deosebire de `Include` (C1), care produce o explozie carteziană prin `LEFT JOIN`-uri multiple și aduce toate coloanele entităților (inclusiv descrieri lungi) urmărite de Change Tracker, și față de `AsSplitQuery` (C2), care elimină duplicarea dar necesită mai multe interogări SQL și materializarea tuturor entităților, proiecția cu `Select` + `AsNoTracking()` transferă din SQL Server strict coloanele afișate și calculează `COUNT(*)` direct în baza de date, fără overhead de memorie pentru Change Tracker.
- **Unde este implementată în aplicație:**
  - **Pagina catalogului (`/Books/Index`):** `Controllers/BooksController.cs` (acțiunea `Index` folosește `.AsNoTracking().Select(...)`, măsoară durata cu `Stopwatch` și numărul de interogări prin `SqlQueryCounter`) și `Views/Books/Index.cshtml` (afișează sub tabel strategia, timpul în `ms` și numărul de interogări SQL).
  - **Serviciul de benchmark și interceptorul SQL:** `Services/BookLoadBenchmark.cs`, `Services/SqlQueryCounter.cs` și endpoint-ul `/api/benchmark/10000` din `Program.cs`.

## 4. Folosirea AI

- **Instrumente folosite:** Gemini
- **La ce pași:** Structurarea interceptorului EF Core (`DbCommandInterceptor`) pentru numărarea interogărilor SQL, scrierea serviciului de import CSV și benchmark (`BookLoadBenchmark`) pentru compararea C1/C2/C3 și formatarea raportului.