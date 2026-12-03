# Oporavak stanja ParcelBox-a

Ovaj primer čuva **bezbednost zauzimanja** i kada se stanje spoljnog uređaja ne može pouzdano proveriti.
Automatski retry koji ponovo otvara vrata može biti opasan: HTTP timeout ne znači da kontroler nije otvorio pretinac.

## Stanja koja zahtevaju pregled

| Stanje | Značenje |
| --- | --- |
| `ParcelStatus.StoragePending = 4` | Smeštanje je započeto; rezultat može biti neizvestan. |
| `ParcelStatus.PickupPending = 5` | Preuzimanje je započeto; vrata su možda otvorena. |
| `CompartmentStatus.Reserved = 3` | Pretinac je atomski zauzet, ali završni status nije potvrđen. |
| `CompartmentStatus.OutOfService = 4` | Operater je isključio pretinac zbog kvara; ne dodeljuje se novim paketima. |

Prijava greške `StorageRecoveryRequired` ili `PickupRecoveryRequired` nije dozvola za novi pokušaj istog
fizičkog postupka. Postojeći redovi ostaju blokirani da bi se sprečila dvostruka dodela ili otvaranje.

## Razrešavanje kroz dashboard

Operater prvo **fizički proveri pretinac**, a zatim u panelu **Operator review** upiše svoje ime,
po potrebi napomenu, i izabere šta je zatekao. Aplikacija ne utvrđuje fizičko stanje i ne otvara
vrata ponovo – samo sprovodi odluku operatera.

| Zaglavljena operacija | Šta je operater zatekao | Odluka | Paket | Pretinac | Pickup pristup |
| --- | --- | --- | --- | --- | --- |
| Smeštanje | paket je u pretincu | **Parcel inside** | `Stored` | `Occupied` | nov kod; SMS posle commit-a |
| Smeštanje | pretinac prazan, vrata ispravna | **Empty, release** | `Registered` | `Available` | – |
| Smeštanje | pretinac prazan, vrata neispravna | **Empty, faulty** (razlog obavezan) | `Registered` | `OutOfService` | – |
| Preuzimanje | pretinac prazan | **Picked up** | `PickedUp` | `Available` | `Used` |
| Preuzimanje | paket je i dalje unutra | **Still inside** | `Stored` | `Occupied` | ostaje `Active` (isti kod) |

Isključeni pretinac se posle popravke vraća u rad dugmetom **Return to service**
(status `Available`, razlog i vreme isključenja se brišu).

Pravila:

- Ime operatera je obavezno (najviše 64 znaka), napomena je opciona (najviše 256 znakova).
- Odluka je dozvoljena samo za paket koji je i dalje u `StoragePending` ili `PickupPending`
  i za pretinac koji je vezan za taj paket.
- Paket, pretinac, pickup pristup i audit zapis menjaju se **u jednoj transakciji**.
  Uslovni prelaz statusa paketa (odnosno pretinca) obezbeđuje da istu operaciju razreši samo jedan operater;
  drugi pokušaj dobija grešku.
- Poruka sa kodom šalje se tek posle commit-a; neuspešna poruka ne poništava odluku.
- Ako fizičko stanje nije moguće utvrditi, ne donositi odluku – operacija ostaje u listi.

| Endpoint | Namena |
| --- | --- |
| `GET /api/recovery/pending` | operacije koje čekaju pregled |
| `POST /api/recovery/storage/{parcelId}` | razrešavanje smeštanja |
| `POST /api/recovery/pickup/{parcelId}` | razrešavanje preuzimanja |
| `POST /api/recovery/compartments/{compartmentId}/return-to-service` | vraćanje pretinca u rad |
| `GET /api/recovery/history` | poslednjih 20 odluka operatera |

## Audit log

Svaka odluka upisuje se u tabelu `recovery_records`: ko je odlučio, kada, za koji paket i pretinac,
koja je odluka i uz koju napomenu. Poslednje odluke prikazuje panel **Recovery history**.
Za razliku od loga aktivnosti u browseru, audit je trajan i isti za sve operatere.

## Dijagnostika (samo čitanje)

Napraviti rezervnu kopiju SQLite baze pre bilo kakve administrativne intervencije.
Primeri upita nad podrazumevanom bazom `parcelbox.db`:

```sql
SELECT Id, TrackingCode, Status, LockerCode, CompartmentNumber
FROM parcels
WHERE Status IN (4, 5);

SELECT Id, LockerCode, Number, Status, ParcelId, OutOfServiceReason
FROM compartments
WHERE Status IN (3, 4);

SELECT TrackingCode, LockerCode, CompartmentNumber, Decision, OperatorName, Note
FROM recovery_records;
```

## Ručna intervencija (rezervna opcija)

Ručne izmene u bazi koriste se samo kada dashboard nije dostupan. Tada važe ista pravila kao i u aplikaciji:
paket, pretinac i pickup pristup usklađuju se u jednoj DB transakciji, nikada samo jedan status,
i ne radi se slepo `UPDATE ... SET Status = Available`. Takva intervencija ne ostavlja audit zapis,
pa je treba posebno evidentirati.

## Zašto nema automatskog rollback-a?

Lokalni SQL rollback ne zatvara fizička vrata i ne povlači poslatu poruku.
Sistem zato prvo trajno rezerviše resurse, a tek onda zove spoljni uređaj.
Do kraja neuspešne operacije ostaje moguće rekonstruisati šta je rezervisano
i sprečiti drugi zahtev da koristi isti resurs.

## Napomena o bazi

Šema se pravi preko `EnsureCreated`, bez migracija. Posle izmena koje dodaju kolone ili tabele
(npr. `OutOfServiceReason`, `OutOfServiceSince`, `recovery_records`) postojeću lokalnu
`parcelbox.db` treba obrisati pre pokretanja.
