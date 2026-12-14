# Mozdulj!

<img src="Mozdulj.Maui/Resources/Splash/splash.svg" alt="Mozdulj! logó" width="96" height="96">

**Személyre szabható, magyar és angol nyelvű, offline használható napi tornaalkalmazás Androidra.**

A Mozdulj! célja, hogy a rendszeres mozgás könnyen beilleszthető legyen a hétköznapokba. Rövid, az egyéni igényekhez igazodó gyakorlatsorokat állít össze, végigvezet a feladatokon, segít követni a fejlődést, és a pihenőnapokat is a fenntartható mozgásrutin részének tekinti.

Az alkalmazás nem egyetlen, mindenkinek azonos edzéstervet kínál: figyelembe veszi a rendelkezésre álló időt, a kívánt nehézséget, a fókuszba helyezett testtájakat, a kedvelt mozgásformákat és az otthon elérhető eszközöket. A felhasználó a gyakorlatokat megismerheti, a napi terveket személyre szabhatja, és a gyakorlattárat saját gyakorlatokkal bővítheti.

> **Platform:** Android · **Technológia:** .NET 10 / .NET MAUI · **Aktuális tesztverzió:** 1.0.0-beta.5 · **Felület nyelve:** magyar / English

## Frissítési kompatibilitás

A masteren a következő béta (`1.0.0-beta.6`, Android verziókód **39**) a korábbi 38-as fejlesztői teszt-APK-ról történő frissítéshez emeli a verziókódot. A funkciók és az alkalmazásazonosító változatlanok. A sikeres aláírt build után a [Releases oldalon](https://github.com/merthb/Mozdulj-app/releases) jelenik meg a csomag. Frissítés előtt készíts adatmentést; az alkalmazást ne távolítsd el.

## Mozdulj! 1.0.0-beta.5

**[Aláírt Android APK letöltése](https://github.com/merthb/Mozdulj-app/releases/download/v1.0.0-beta.5/Mozdulj-v1.0.0-beta.5.apk)** · [Beta.5 Release és változáslista](https://github.com/merthb/Mozdulj-app/releases/tag/v1.0.0-beta.5)

A master ágon elérhető béta Android-verziója `1.0.0-beta.5`, belső verziókódja **37**. A sikeres #57-es GitHub Actions futás aláírt, ellenőrzött APK-t készített a [#25-ös összevont fejlesztésből](https://github.com/merthb/Mozdulj-app/pull/25). A kiadáshoz csatolt APK közvetlenül letölthető a fenti hivatkozásról. Az eredeti build artifactja az Actions futásban is elérhető a megőrzési időn belül.

A beta.5 közzétett [GitHub pre-release](https://github.com/merthb/Mozdulj-app/releases/tag/v1.0.0-beta.5), közvetlenül letölthető aláírt APK-val. Továbbra is béta tesztverzió.

**A beta.5 főbb újdonságai:**

- Magyar és angol felület, alkalmazáson belüli nyelvválasztással.
- **269 jóváhagyott, kétnyelvű alapgyakorlat** (v66), részletes útmutatókkal és önálló 3D modellekkel.
- Az alapgyakorlatok tartalma írásvédett; saját gyakorlatok továbbra is létrehozhatók és szerkeszthetők.
- Összevont kétoldali gyakorlatok, irányonkénti idő- és ismétléscélok, egységesített testtájbesorolás.
- Megújult 3D szerkesztő, kompakt vezérlés, visszavonás/újraalkalmazás, pózsablonok, menthető piszkozatok és geometriai ellenőrzések.
- Animált 3D útmutató a gyakorlatok megtekintésekor és a gyakorlás során, ahol a modell és az irány ezt lehetővé teszi.
- Új alkalmazásikon, indítóképernyő és Android értesítési ikon.
- A korábbi világos/sötét és magas kontrasztú témák, helyi zene, adatmentés és napi emlékeztető továbbra is elérhető.

**Frissítés:** a letöltött APK-t telepítsd a meglévő alkalmazásra. **Ne távolítsd el előtte:** azonos alkalmazásazonosító és aláírás mellett a helyi adatok megmaradhatnak. Frissítés előtt készíts teljes adatmentést a Profilban. A telefon kérheti az ismeretlen alkalmazások telepítésének engedélyezését.

A beta.5 automatikus buildje sikeres; a készülékes regressziós tesztelés még folyamatban van. A fő funkciók offline működnek, a YouTube Music külső online szolgáltatástól függ.

## Mire használható?

- **Napi átmozgatásra:** néhány perces, otthon is elvégezhető mozgásprogramokhoz.
- **Személyre szabott edzéshez:** kiválasztott testtájak, célok, mozgástípusok és nehézség szerint.
- **Mobilizálásra, nyújtásra és erősítésre:** bemelegítéssel, fő gyakorlati résszel és levezetéssel.
- **Gyakorlatok megismerésére:** részletes szöveges útmutatóval, gyakori hibákkal, biztonsági megjegyzésekkel és 3D szemléltetéssel.
- **Rutinépítésre:** heti célokkal, teljesítési naplóval, pontokkal, szintekkel, jelvényekkel és mozgássorozatokkal.
- **Tudatos regenerációra:** vezetett, tízperces relaxációval, amely a pihenőnapokon is segíthet megőrizni a mozgássorozatot.

A Mozdulj! elsősorban az önálló, otthoni gyakorlást támogatja. A gyakorlatok és 3D ábrák tájékoztató jellegűek; nem helyettesítik az orvosi, gyógytornászi vagy edzői útmutatást.

## Az alkalmazás fő részei

Az Androidon felül elhelyezett navigáció öt területre osztja a funkciókat:

| Menüpont | Feladata |
| --- | --- |
| **Ma** | A napi három gyakorlatsor, a regenerációs lehetőség és az aktuális haladás áttekintése. |
| **Tár** | A gyakorlatok keresése, szűrése, megtekintése, ki-/bekapcsolása és saját gyakorlatok szerkesztése. |
| **Célok** | Heti célok, XP, szintek, mozgássorozat, havi kihívások és jelvények. |
| **Napló** | Korábbi edzések és regenerációk, aktív napok, mozgásidő és havi összesítések. |
| **Profil** | Nyelv, megjelenés, edzésbeállítások, személyes preferenciák, eszközök, értesítések és adatmentés. |

## 1. Első indítás és személyre szabás

Az első használatkor az alkalmazás magyar vagy angol nyelvválasztót jelenít meg, majd bekéri a mozgástervezéshez szükséges alapbeállításokat. A napi tervek és a havi célok ezek mentése után állnak össze. A beállítások később a Profilban módosíthatók.

### Nyelv

A **Profil → Nyelv** részen bármikor váltható a magyar és az angol felület. A nyelvválasztás független a telefon rendszernyelvétől, és frissítéskor megmarad. A korábbi, kizárólag magyar változatból frissítve a magyar marad az alapértelmezett nyelv. A gyári gyakorlatnevek, leírások, kategóriák, testtájak, eszközök és a 3D útmutató feliratai a kiválasztott nyelven jelennek meg.

### Megjelenés és akadálymentesség

A **Profil → Megjelenés** részen világos vagy grafitszürke sötét téma választható, és mindkettőhöz külön **magas kontraszt** kapcsolható. A választás az alkalmazás újraindításakor is megmarad. A natív felületek követik a készülék betűméret-beállítását; nagy betűknél a legtöbb központi vezérlő automatikusan több helyet kaphat. A navigáció feliratai a rendelkezésre álló helyhez igazodnak.

### Állítható paraméterek

| Beállítás | Lehetőségek és szerep |
| --- | --- |
| **Gyakorlatsor időkerete** | 5, 10, 15, 20 vagy 30 perc. |
| **Nehézségi szint** | Kezdő, középhaladó vagy haladó. A tervező ennek megfelelően válogat a gyakorlatokból. |
| **Átvezetési idő** | 5–10 másodperc a gyakorlatok között. |
| **Heti mozgáscél** | 1–7 aktív nap hetente. |
| **Fókusztesttájak** | Azok a területek, amelyekre a felhasználó több figyelmet szeretne fordítani. |
| **Kedvelt mozgástípusok** | Például mobilizálás, nyújtás, erősítés, egyensúly, átmozgatás vagy légzőgyakorlat. |
| **Elérhető eszközök** | Az otthon ténylegesen rendelkezésre álló felszerelés. |
| **Hangok** | Visszaszámlálási hangjelzések és relaxációs háttérzene be-/kikapcsolása. |
| **Napi emlékeztető** | Bekapcsolható értesítés, szabadon beállított időponttal. |

A többszörös választások **kompakt, kijelölhető gombokkal** működnek. Ugyanarra az elemre újra koppintva a kijelölés megszüntethető. A testtájak csoportosított választóban szerepelnek: **Felsőtest**, **Alsótest**, valamint önálló **Teljes test** lehetőség. A csoportokon belüli „Mind” vezérlővel egyszerre több elem is kijelölhető.

A besorolás alapelve, hogy a derék, a has és a mellkas a felsőtesthez; a medence, a csípő, az ágyék és a lábak az alsótesthez tartoznak. A gyakorlatokhoz a rögzített, kétnyelvű testtájlistából választhatók fő testtájak és részletes testrészek; szabad szöveges új testtáj nem vehető fel.

Ha egy profilbeállítás az edzéstervet is érinti, az alkalmazás felajánlja, hogy a még el nem kezdett napi tervekre rögtön, vagy csak a következő naptól legyen hatással. A már elkezdett vagy lezárt gyakorlatsorokat nem írja felül automatikusan. A folyamatban lévő havi kihívások újratervezéséről külön lehet dönteni.

## 2. Napi gyakorlatsorok

Minden edzésnaphoz **három különböző alap gyakorlatsor** tartozik:

1. **Kímélő aktiválás** – átmozgatás, kontroll és könnyebb aktív feladatok.
2. **Erő és stabilitás** – célzott izomaktiválás és stabilizáló gyakorlatok.
3. **Egyensúly és testtudat** – változatos, tudatosan végzett mozdulatok.

A tervek nem véletlenszerű gyakorlatlisták. A tervező figyelembe veszi többek között:

- a választott időkeretet, nehézséget, fókusztesttájakat és mozgásformákat;
- a gyakorlatokhoz szükséges eszközöket és azok elérhetőségét;
- a mozgásfázisok egymásra épülését és a célzott testtájak kapcsolatát;
- a korábban elvégzett feladatokat, hogy a gyakorlás változatos maradjon;
- a kedvenceket és a kifejezetten kért gyakorlatokat;
- a több irányban, illetve mindkét oldalon végzendő mozgások céljait.

### Bemelegítés, fő rész, levezetés

A gyakorlatsorok **három blokkra** épülnek. A fő rész terheléséhez igazodó bemelegítés előkészíti a mozgást, a levezetés pedig az érintett területek fokozatos megnyugtatását szolgálja. A rendszer nem tölt fel mindenáron egy időkeretet oda nem illő feladatokkal: a mozgásanyag összhangja elsőbbséget élvez a névleges percszám pontos kitöltésével szemben.

### A gyakorlatsor testreszabása indítás előtt

Az előnézetben a felhasználó:

- **megnyithatja a gyakorlat részleteit** a gyakorlat sorára koppintva;
- **másik gyakorlatra cserélhet** egy feladatot a jobb oldalon található Csere gombbal;
- **kötelező gyakorlatokat jelölhet ki**, amelyek köré a rendszer újraösszeállítja a még el nem kezdett tervet;
- az egyes gyakorlatok melletti kompakt **↑ / ↓ gombokkal egy-egy pozícióval feljebb vagy lejjebb helyezheti** a feladatokat azonos edzésblokkon belül;
- a cserelehetőségeknél **kihagyhat egy-egy nem kívánt feladatot**, ha a terv összhangja ezt megengedi.

A kihagyható gyakorlatok száma az időkerettől függ:

| Gyakorlatsor hossza | Legfeljebb kihagyható feladat |
| --- | ---: |
| 5–10 perc | 1 |
| 15–20 perc | 2 |
| 30 perc | 3 |

A korábban külön jobb és bal oldali alapgyakorlatok összevont, önálló elemekként szerepelnek. Az irányonként megadott idő- vagy ismétléscélokat a lejátszó egymás után kezeli; az összevont gyakorlat egyetlen feladatnak számít a cserénél, átrendezésnél és kihagyásnál. Az adott blokk legelső vagy legutolsó lehetséges helyén a megfelelő nyíl inaktív. Sorrendváltás után a lista igyekszik megőrizni a görgetési pozícióját. Kötelező gyakorlat nem hagyható ki. A módosítás nem bonthatja meg a szükséges bemelegítést, fő részt vagy levezetést.

A szerkesztés és átrendezés csak **az edzés elindítása előtt** érhető el. A már folyamatban lévő terv megőrződik, nem alakul át váratlanul.

### Gyakorlatsor-állapotok

- **Elérhető:** még nem kezdődött el.
- **Folytatható:** megkezdett, félretett, de még nem lezárt gyakorlatsor.
- **Részben teljesítve:** lezárt edzés, amelyből legalább egy feladat elkészült, de nem az összes.
- **Teljesítve:** a gyakorlatsor valamennyi feladata elkészült.

Az edzés megszakítható és később folytatható. A lezárás különösen fontos az aktivitási statisztikáknál: önmagában az, hogy egy gyakorlat már elkészült, **még nem teszi aktívvá a napot**, amíg a teljes gyakorlatsor folytatható állapotban van.

## 3. Edzéslejátszó és segítség gyakorlás közben

Az edzéslejátszó feladata, hogy a telefon folyamatos figyelése nélkül is követhető legyen a gyakorlás.

- **Időzített és ismétlésszám-alapú gyakorlatokat** is kezel, irányonkénti célokkal és az oldalak közötti váltással.
- Az első gyakorlat előtt rövid felkészülési visszaszámlálást ad.
- A visszaszámláló **3, 2 és 1 másodpercnél** hangjelzést ad, a **0. másodpercnél** eltérő záróhang szól.
- A gyakorlatok közötti **átvezetési idő** a profilban állítható.
- Átvezetéskor megjelenik a következő gyakorlat neve és **lépésenkénti útmutatója**.
- Ha a következő feladathoz eszköz szükséges, a felület azt **kiemelten jelzi**.
- Az edzés **szüneteltethető**, a félbehagyott állapot menthető és folytatható.
- Az elvégzett feladatok, az aktívan eltöltött idő és a pontok bekerülnek a helyi előzményekbe.
- A gyakorlatokhoz tartozó 3D útmutató követheti az időzítést és a kiválasztott mozgásirányt; ha egy útvonal nem játszható le a geometriai ellenőrzések mellett, állókép jelenik meg.

A gyakorlatsor egyes feladatainál és a részletes leírásban is látható, hogy az adott mozgáshoz milyen eszköz szükséges. Ha nincs szükség külön felszerelésre, ezt az alkalmazás külön jelzi.

## 4. Gyakorlattár

Az alkalmazás **269 jóváhagyott alapgyakorlatból álló v66-os katalógussal** rendelkezik. Mindegyik gyakorlat magyar és angol leírást, valamint saját szemléltető 3D modellt kapott. Az összevonások során kivont 50 régi definíció külön archívumban marad a történeti adatok kompatibilitásához, nem jelenik meg választható alapgyakorlatként. A gyűjtemény általános átmozgató, mobilizáló, nyújtó, erősítő, egyensúlyfejlesztő, légző és jógából ismert mozdulatokat is tartalmaz.

### Keresés és szűrés

A Tár nézetben lehetőség van:

- magyar vagy angol név, illetve testtáj szerinti keresésre;
- mozgástípus és érintett testtáj szerinti szűrésre;
- **összes**, **alap** és **saját** gyakorlat közötti gyors váltásra;
- piszkozatok és kikapcsolt gyakorlatok megjelenítésére;
- csak kedvencek, illetve a rendelkezésre álló eszközökkel végezhető gyakorlatok szűrésére.

A lista fokozatosan tölti be a kártyákat, hogy hosszú katalógus esetén is kezelhető maradjon. **A kártyák magassága a több sorba törő címekhez és a műveletgombokhoz igazodik**, a gombok keskeny képernyőn új sorba rendeződhetnek. A már megnyitott gyakorlattár és a szűrési adatok lehetőség szerint újrahasznosulnak. A kártyákon végzett műveletek után, illetve a részletoldalról visszalépve a rendszer törekszik a **görgetési pozíció megőrzésére**. A hosszú lista aljáról külön **„Tetejére”** gombbal lehet visszaugrani.

### Gyakorlatok kezelése

A gyakorlatoknál elérhető a:

- **bekapcsolás és kikapcsolás**, egyértelmű feliratú kapcsológombokkal;
- **kedvencnek jelölés** és a kedvencjelölés eltávolítása;
- **részletes megtekintés**;
- **saját gyakorlat szerkesztése** és új saját gyakorlat létrehozása;
- saját gyakorlatok **piszkozatként mentése, aktiválása és archiválása**.

A kikapcsolt vagy még nem aktív gyakorlatok nem vesznek részt a szokásos automatikus edzéstervezésben. A korábbi teljesítések archiváláskor is megmaradnak.

A beépített gyakorlatok teljes tartalma **írásvédett**: a név, a leírás, a besorolás, a célok és a 3D modell sem módosítható, és az alapgyakorlat nem törölhető. A felhasználó ki- és bekapcsolhatja, kedvencként jelölheti és megtekintheti őket. A saját gyakorlatok teljes szerkesztési lehetősége megmaradt.

### Mit tartalmaz egy gyakorlat adatlapja?

- név, mozgástípus, érintett testtájak, nehézség;
- bemelegítéshez, fő részhez vagy levezetéshez tartozó besorolás;
- célzott időtartam vagy ismétlésszám;
- szükséges felszerelés;
- rövid összefoglaló és **kiinduló testhelyzet**;
- **lépésenkénti végrehajtási leírás**;
- **gyakori hibák** és biztonsági tudnivalók;
- megtekinthető, adott esetben többfázisú **3D mozgásábra**.

A **saját gyakorlatok** általános szerkesztése a gyakorlattárból megnyitott adatlapról indítható. A saját 3D ábra közvetlenül a 3D megtekintő „✎ Szerkesztés” gombjával is módosítható. Az alapgyakorlatok, valamint a gyakorlatsorból és edzés közben megnyitott gyakorlatok csak megtekinthetők.

### Saját gyakorlatok

Új gyakorlat rögzítésekor többek között megadható a neve, típusa, testtájai, nehézsége, edzésfázisa, eszközigénye, idő- vagy ismétléscélja, leírása és biztonsági megjegyzése. Hiányos adatokkal **piszkozat** menthető, de automatikus tervezéshez csak a megfelelően kitöltött, aktív gyakorlatok használhatók.

A saját gyakorlat szövege magyarul és angolul is megadható, a két nyelv között a szerkesztőben lehet váltani. Legalább az egyik nyelven szükséges név és végrehajtási leírás; hiányzó fordításnál a másik nyelv szövege jelenik meg. A testtájak a rögzített fő- és részletes listából választhatók. A 3D ábra opcionális; a saját gyakorlatokat az alkalmazás nem tekinti szakmailag felülvizsgáltnak.

## 5. 3D mozgásábrák és pózszerkesztő

A Mozdulj! egyik központi eleme a **forgatható, térbeli csontvázmodell**, amely a testhelyzeteket és a mozgásfázisokat szemlélteti. A megjelenítés az alkalmazással csomagolt, helyben működő **WebGL-alapú** nézetet használja; a 3D nézethez nincs szükség külön online szolgáltatásra.

A katalógusban a legtöbb mozgásos gyakorlat **három szemléltető fázissal** jelenik meg:

1. **Kiinduló helyzet** – az induló testtartás.
2. **Mozdulat** – az elmozdulás vagy a gyakorlat hangsúlyos szakasza.
3. **Visszatérés** – a kiinduló vagy nyugalmi helyzet felé történő mozgás.

A tartott, statikus pózoknál egyetlen helyzet is elegendő lehet. A fázisok manuálisan léptethetők, és ellenőrzött átmenetekkel animált előnézet is lejátszható. Többirányú mozgásokhoz külön fázisútvonalak, statikus kitartásokhoz megfelelő álló pózok tartozhatnak. Ez nem jelent minden esetben folyamatos, élethű animációt.

### A 3D szerkesztő lehetőségei

A 3D szerkesztő kizárólag saját gyakorlatoknál használható. A modell közvetlenül, testpontok húzásával és az ízületi paramétereket szabályozó csúszkákkal alakítható. A kamera és a modell vezérlése elkülönül.

- Kompakt alapvezérlés, szükség szerint megnyitható haladó beállításokkal.
- Fej, törzs, medence, lapocka, karok, lábak és finomabb ízületi mozgások szabályozása.
- Pózsablonok, fázisok hozzáadása és másolása, átmeneti időzítés, kitartás és mozgásirány megadása.
- Többlépéses visszavonás és újraalkalmazás, valamint megszakított szerkesztéshez visszaállítható piszkozat.
- Testpontok és eszközök rögzítése, többpontos szalagvezetés (akár négy rögzítési pont), ütközés- és elérési korlátok figyelembevétele.
- Animált előnézet, geometriai ellenőrzés és fázisok összehasonlítása.

A jógapánt, a gumiszalag és a miniband külön eszköztípusok.

A 3D szerkesztőből **mindig oda lehet visszatérni, ahonnan megnyitották**. A saját gyakorlat gyakorlattárból megnyitott 3D megtekintőjének „✎ Szerkesztés” gombja közvetlenül a 3D szerkesztőt nyitja meg. Mentés után a módosított modell azonnal rögzül, a leírás változatlan marad, és a megtekintő frissített ábrája jelenik meg. A **Mentés** és a **Mégse** is a 3D megtekintőre visz vissza. Ha viszont a 3D szerkesztő a **teljes gyakorlatszerkesztőből** nyílt, oda tér vissza, és a 3D módosítása a teljes gyakorlat mentésével véglegesíthető.

A modellekhez geometriai ellenőrzések tartoznak, ugyanakkor **a 3D ábrák szemléltető jellegűek, nem minden póz szakmailag hitelesített**. Egyes apró csukló-, kéz-, boka- vagy lábujjmozgások korlátozott pontossággal ábrázolhatók. A pontos kivitelezésnél mindig a szöveges leírás az elsődleges, és fájdalmat okozó mozdulatot nem szabad erőltetni.

## 6. Relaxáció és regeneráló nap

A három alap gyakorlatsor mellett minden nap elérhető egy **különálló, tízperces regeneráló program**. Edzés és relaxáció lejátszása közben a telefon képernyőjét az alkalmazás **ébren tartja**; a lejátszóból kilépve ez a beállítás megszűnik.

- Egyetlen, **megszakítás nélküli ellazulási szakaszból** áll.
- Nem tartalmaz gyakorlatcserét, külön átvezetéseket vagy feladatkihagyást.
- Rövid, természetes hangvételű útmutatást ad a test ellazításához és a figyelem visszatereléséhez.
- A relaxáció **nem szüneteltethető**. A képernyőn lévő és a felső navigációs **Kilépés** gomb, valamint az Android visszalépésének használatakor megerősítés kéri, hogy a felhasználó valóban megszakítja-e a pihenést; az üzenet jelzi, hogy akkor **teljes tíz percet elölről kell kezdenie**. Ha a rendszer háttérbe kerül vagy más módon megszakad a folyamat, az alkalom jóváírás nélkül újrakezdődik.
- Igény szerint háttérzene szólhat alatta.

A zene be- és kikapcsolható. A **beépített zene** és a **saját zenék** külön választhatók; saját zene esetén **több hangfájlból rendezett lejátszási lista** állítható össze. A listában a számok feljebb és lejjebb mozgathatók, illetve eltávolíthatók. A fájlok az alkalmazás saját tárhelyére másolódnak, offline is használhatók, a lista a tíz perc alatt sorrendben szól, majd szükség esetén újraindul.

Alternatívaként elmenthető egy **YouTube Music-lejátszási lista hivatkozása**, de a zeneforrás csak akkor jelenik meg, ha a telefonon telepítve van a YouTube Music alkalmazás és a felhasználó megerősítette, hogy rendelkezik **YouTube Music Premium vagy YouTube Premium** előfizetéssel. A telepítést az alkalmazás ellenőrzi; az előfizetést nem tudja automatikusan ellenőrizni.

A relaxáció előnézetében a **„YouTube Music megnyitása”** gomb a mentett listát a telepített YouTube Music alkalmazásban nyitja meg. A felhasználó ott indítja a zenét, majd visszatér a Mozdulj!-ba, és elindítja a tízperces relaxációt. A lista **nem indítható garantáltan az alkalmazás elhagyása nélkül**: a YouTube Music nem biztosít ehhez nyilvános, teljes értékű Premium-lejátszási API-t. A Mozdulj! nem tölti le és nem játssza le saját maga a YouTube Music-hangfolyamot.

**YouTube Music mini-lejátszó:** a relaxáció előnézetében és a futó relaxáció alatt az aktuális szám címe és előadója, valamint a **lejátszás/szünet, előző és következő** vezérlők megjelenhetnek. Ezek az Android `MediaSession` felületén működnek; a használatukhoz a felhasználónak külön engedélyeznie kell a **rendszerszintű értesítés-hozzáférést**. Ez a jogosultság önmagában széles körű (más alkalmazások értesítéseihez is hozzáférést biztosíthat); a Mozdulj! megvalósítása kizárólag a YouTube Music aktív médiaállapotát kérdezi le, más értesítéseket nem dolgoz fel vagy tárol. Az engedély bármikor visszavonható.

**A relaxáció megszakításakor és sikeres befejezésekor** a Mozdulj! szüneteltetési parancsot küld a YouTube Musicnak, ha van elérhető média-munkamenet és szükséges jogosultság. A kilépési megerősítés **„Maradok”** válasza nem állítja le a zenét. A szüneteltetés kérése és a külső alkalmazás által való végrehajtása külön dolog, ezért az eredmény készülékfüggő. A YouTube Music saját alkalmazásablakát a Mozdulj! nem zárja be. Ebben a módban a Mozdulj! saját relaxációs zenéje nem indul el.

A teljes tíz perc elvégzése **megvédheti az aktuális mozgássorozatot**, de a regeneráció **nem számít aktív edzésnapnak, és nem jár érte XP**. Ez tudatos különbség: a pihenés segíti a szokás fenntartását, de nem helyettesíti a lezárt alap gyakorlatsort az aktív napok statisztikájában.

## 7. Aktív napok, mozgássorozat és napváltás

### Mitől lesz aktív egy nap?

**Aktív napot csak lezárt alap gyakorlatsor eredményez**, ha legalább egy gyakorlat valóban elkészült.

| Gyakorlatsor állapota | Aktív napot ad? |
| --- | --- |
| Elérhető, még nem kezdődött el | Nem |
| Folyamatban, folytatható | Nem |
| Lezárt, részben teljesített | **Igen**, ha legalább egy gyakorlat elkészült |
| Lezárt, teljesen teljesített | **Igen** |
| Teljes tízperces regeneráció | Nem; külön a mozgássorozatot védi |

A már elvégzett gyakorlatok után járó XP ettől függetlenül rögzülhet, de a napi aktivitás és a heti cél csak a gyakorlatsor lezárása után frissül.

### Éjjeli baglyoknak is megfelelő napváltás

Az alkalmazás egy edzésnapot **hajnali 02:00-tól a következő nap 01:59:59-ig** számít, a telefon helyi ideje szerint. Így egy éjfél után, de hajnali kettő előtt befejezett edzés még az előző edzésnaphoz tartozik. A szabály a napi programok, a mozgássorozat és az aktivitási összesítések számításában is szerepet kap.

### Streak és regenerációs védelem

A mozgássorozat (*streak*) a rendszeres aktivitást követi. Egy kihagyott nap bizonyos feltételek mellett **streak freeze** segítségével védhető meg. A fagyasztások külön gyűjthető erőforrások, készletük korlátozott, és a felhasználó által megszerzett összes XP-t nem csökkentik.

A teljes regeneráció a sorozat megőrzésének másik lehetősége. **Sem a freeze, sem a regeneráció nem növeli a havi aktív napok számát.**

## 8. Motiváció, kihívások és jutalmak

A Mozdulj! többféle, egymást kiegészítő ösztönzőt kínál:

- **XP (tapasztalati pont):** az elvégzett gyakorlatokért járó pont, amelyből hosszú távú fejlődés követhető.
- **Szintek:** a megszerzett XP alapján emelkedő szintjelző és következő célérték.
- **Streak:** egymáshoz kapcsolódó aktív vagy védett napok sorozata.
- **Streak freeze:** korlátozottan gyűjthető védelem kimaradt napokra.
- **Heti cél:** előre meghatározott számú aktív nap és annak teljesítési visszajelzése.
- **Havi kihívások:** személyes beállításokhoz igazodó, három különböző cél; több elérhető jutalomszinttel.
- **Jelvények:** tartós eredmények, például első gyakorlat, változatos mozgások, kitartás vagy rendszeres regeneráció után.

A havi kihívások a hónap kezdetén rögzített célokat követik, így a közben változó gyakorlattár vagy szokások nem módosítják önkényesen a korábbi teljesítést. A már megszerzett jelvények megmaradnak. A rendszer azt is korlátozza, hogy ugyanazzal a gyakorlattal egyetlen napon belül korlátlan kihíváselőnyt lehessen szerezni.

## 9. Mozgásnapló és statisztikák

A **Napló** a korábban rögzített tevékenységeket hónaponként tekinthető át. A főbb adatok:

- aktív napok és lezárt gyakorlatsorok száma;
- teljesített gyakorlatok és megszerzett XP;
- a mért mozgásidő, ha az adott edzésről rendelkezésre áll időadat;
- részben teljesített programok és regenerációs alkalmak;
- heti célok teljesülése;
- dátumonkénti részletek és havi összesítések.

A régebbi, időmérést nem tartalmazó eredményeknél a program nem állít be kitalált időtartamot, hanem jelzi, hogy a pontos mozgásidő nem ismert.

## 10. Értesítések és hangbeállítások

A napi emlékeztető **opcionális Android-értesítés**, amelynek időpontja a Profilban módosítható. Célja, hogy figyelmeztessen, ha az aktuális edzésnapon a mozgássorozatot még sem edzéssel, sem megfelelő regenerációval nem sikerült előrevinni vagy megvédeni.

Az értesítés a Mozdulj! új logójának monokróm jelét használja, a szöveg és az értesítési csatorna neve a választott alkalmazásnyelvhez igazodik. Az értesítéshez a telefon rendszerengedélye szükséges; ennek meglétét a bekapcsolt emlékeztető beállításainak mentésekor az alkalmazás ellenőrzi, szükség esetén engedélyt kér. A kézbesítés **nem percre pontos**: az Android energiatakarékossági és értesítési beállításai késést okozhatnak.

Az időzítő hangjelzései és a relaxációs zene egymástól függetlenül kapcsolhatók. A hangjelzések célja, hogy gyakorlás közben ne kelljen folyamatosan a képernyőt nézni.

## 11. Helyi adatok, importálás és biztonsági mentés

A Mozdulj! **offline szemléletű alkalmazás**: a gyakorlattár, az edzéstervek, a profilbeállítások és az előzmények helyben kezelhetők. A fő funkciókhoz nincs szükség felhasználói fiókra vagy állandó internetkapcsolatra.

### Mit tárol az alkalmazás?

- személyes edzésbeállítások és választott eszközök;
- választott alkalmazásnyelv és megjelenési beállítások;
- saját gyakorlatok, piszkozatok és aktiválási állapotok;
- kedvencek és kikapcsolt gyakorlatok;
- napi tervek és folyamatban lévő edzések állapota;
- teljesítések, mozgásidők, XP, szintek, jelvények és kihívások;
- a regenerációk és a mozgássorozat védelmének adatai;
- a felhasználó által kiválasztott **relaxációs hangfájlok** helyi másolatai, lejátszási sorrendje és zenei beállításai.

### Mentési és visszaállítási lehetőségek

A Profil oldalon két külön műveletcsoport található:

1. **Gyakorlattár importálása/exportálása (JSON):** a gyakorlatok és kapcsolódó állapotok átadása. Importáláskor választható az újak hozzáadása, az összefésülés vagy a saját lista cseréje.
2. **Teljes adatmentés és visszaállítás (JSON):** profil, nyelv, kedvencek, előzmények, eredmények, saját gyakorlatok és aktiválási állapotok mentése.

A teljes mentés haladási adatai **helyi kulccsal hitelesítettek**. Normál visszaállításkor az alkalmazás ellenőrzi az eredeti telepítés kulcsával készített HMAC-aláírást; a mentés utólagos módosítása vagy más telepítés kulcsa ilyenkor hibát okoz.

**Régebbi mentések visszaállítása:** **ugyanaz a „Teljes adatmentés visszaállítása (.json)” gomb** kezeli a korábbi verziókból származó mentéseket is, mind a Profil oldalon, mind az első beállítások előtt. Normál esetben a fájl HMAC-hitelesítésével tölti vissza a mentést, további lépés nélkül. **Újratelepítés után a korábbi hitelesítő kulcs elveszhet.** Ha a mentés aláírása nem egyezik az új telepítés kulcsával, az alkalmazás figyelmeztet: a korábbi kulcs nélkül nem igazolható, hogy a fájl sértetlen-e. Csak **kifejezett jóváhagyással** engedélyezhető a helyreállítás. A fájl formátuma, aláírási mezőinek szerkezete, adatsémája és a gyakorlatadatok továbbra is ellenőrzésre kerülnek. **Ez a jóváhagyott útvonal nem biztosít kriptográfiai eredet- vagy sértetlenség-ellenőrzést**, ezért kizárólag saját, megbízható mentéssel használandó. Utána az új telepítésből érdemes ismét teljes mentést készíteni.

A személyes relaxációs hangfájlok **nem tárolódnak a teljes JSON-mentésben**, csak a fájlhivatkozásaik. Visszaállításkor a program ellenőrzi, hogy ezek léteznek és olvashatók-e; a hiányzó fájlok **nem kerülnek vissza a lejátszási listába**, és erről visszajelzést ad. Újratelepítés után a hiányzó saját hangfájlokat ismét ki kell választani. A mentésfájlt eredeti formájában is őrizd meg.

A rendszer verziózott adatstruktúrát és migrációs lépéseket használ. A v66-os katalógusra frissítéskor a gyári gyakorlatok korábbi egyéni szöveg- és pózfelülírásai eldobásra kerülnek, erről az alkalmazás tájékoztatást ad. Régi mentés vagy gyakorlattár importálása sem írhatja felül a jóváhagyott alapgyakorlatokat. A saját gyakorlatok, kedvencek, kikapcsolt állapotok, előzmények és eredmények megőrzését a migráció kezeli; az összevont elemekhez kapcsolódó régi azonosítók átvezethetők. Az alkalmazás frissítéséhez ugyanaz az Android-alkalmazásazonosító és megfelelő aláírás szükséges.

## 12. Technikai felépítés

A Mozdulj! **.NET 10-re és .NET MAUI-ra épülő, elsősorban Androidra célzott natív alkalmazás**. A feladatokat három nagyobb komponens választja szét:

| Komponens | Felelősség |
| --- | --- |
| **Mozdulj.Core** | Gyakorlatadatok, edzéstervezés, anatómiai és sorrendi szabályok, aktivitás, jutalmak, kihívások, adatellenőrzés és migráció. |
| **Mozdulj.Maui** | Androidos felhasználói felület, képernyők, navigáció, helyi tárolás, hangok, értesítések és a beágyazott 3D nézet. |
| **Mozdulj.Tests** | Az alapvető üzleti és adatkezelési szabályok forrásoldali ellenőrzései. |

A 3D megjelenítő az alkalmazásba csomagolt **HTML/JavaScript/WebGL** felületet használja, amelyet a MAUI-s **WebView** jelenít meg. A gyakorlatok és beállítások tárolásának alapja a **JSON**. A nagy gyakorlattár megjelenítését fokozatos listaépítés és a már betöltött adatok újrahasznosítása segíti.

**Projektadatok:**

| Tulajdonság | Érték |
| --- | --- |
| Alkalmazás neve | Mozdulj! |
| Aktuális master tesztverzió | **1.0.0-beta.5** · [aláírt build #57](https://github.com/merthb/Mozdulj-app/actions/runs/49305135526) |
| Legutóbbi GitHub Release | [`v1.0.0-beta.5`](https://github.com/merthb/Mozdulj-app/releases/tag/v1.0.0-beta.5) |
| Android APK | **1.0.0-beta.5** · verziókód: **37** |
| Alapkatalógus | v66 · 269 gyakorlat |
| Android alkalmazásazonosító | `hu.mozdulj.preview` |
| Célkeretrendszer | `net10.0-android` |
| Minimum Android API | 24 (Android 7.0) |
| Felhasználói felület | Magyar / English |
| Elsődleges működés | Offline, helyi adattárolással |

### Fejlesztés és futtatás

A forrás Visual Studióban, telepített **.NET 10 SDK**, **.NET MAUI** és **Android workload** mellett nyitható meg és fordítható. Az Android-alkalmazáshoz megfelelő Android SDK, emulátor vagy csatlakoztatott készülék szükséges.

A projekt forráscsomagja **nem azonos egy kész, aláírt és telepíthető APK-val**. A `master` ágra érkező commitok után a **GitHub Actions automatikusan épít és ellenőrzi az aláírt Android APK-t**, amely a sikeres futás `Artifacts` részében található. A beta.5 aláírt APK-ja önálló GitHub Release-ként is elérhető, az Actions artifact lejáratától függetlenül.

A fejlesztői ágakon a CI futtatja a JavaScript 3D regressziós teszteket, a célzott Core regressziókat és az Android-fordítást. Helyben a megfelelő SDK és Node.js mellett:

```bash
node --test Mozdulj.Tests/rig-editor.test.cjs
dotnet run --project Mozdulj.Tests/Mozdulj.Tests.csproj --configuration Release -- --backup-recovery-only
```

Az iOS-port külön, még nem kész fejlesztés ([#18](https://github.com/merthb/Mozdulj-app/issues/18), [#19](https://github.com/merthb/Mozdulj-app/pull/19)); a master jelenleg Androidot céloz.

A sikeres CI-fordítás nem helyettesíti az eszközön történő tesztelést: a zene, a relaxáció megszakítás utáni újrakezdése, a kijelző ébren tartása, az értesítések, a gombos sorrendváltás, a 3D nézet és a különböző Android-verziók továbbra is készülékes ellenőrzést igényelnek.

## 13. Fontos használati tudnivalók és korlátok

- A program a **rendszeres, fokozatos mozgás** támogatására készült, nem orvosi diagnosztikai vagy rehabilitációs eszköz.
- A gyakorlatok biztonságos végrehajtásához a szöveges útmutató és az egyéni terhelhetőség az elsődleges; a 3D nézet **szemléltetés**, nem szakmailag hitelesített mozgásrögzítés.
- Szokatlan fájdalom, szédülés vagy bizonytalanság esetén a gyakorlatot abba kell hagyni, és szükség esetén szakember tanácsát kell kérni.
- A választott nehézség, időkeret és eszközök miatt előfordulhat, hogy a rendszer nem tud megfelelően összeillő gyakorlatsort előállítani. Ilyenkor a profilbeállításokat érdemes módosítani.
- A heti cél, az aktív napok és a streak **nem azonos fogalmak**: egy végigvitt regeneráció megvédheti a sorozatot, de nem helyettesíti az aktív edzésnapot.
- A személyes adatok helyi tárolása miatt a készülék elvesztése vagy az alkalmazás eltávolítása adatvesztéssel járhat, ha nincs használható mentés.

---

**Mozdulj! — néhány perc tudatos mozgás, a saját tempódban.**
