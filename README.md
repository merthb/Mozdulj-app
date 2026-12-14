# Mozdulj!

<img src="Mozdulj.Maui/Resources/Splash/splash.svg" alt="Mozdulj! logó" width="96" height="96">

**Személyre szabható, magyar és angol nyelvű, offline használható napi tornaalkalmazás Androidra.**

A Mozdulj! célja, hogy a rendszeres mozgás könnyen beilleszthető legyen a hétköznapokba. Rövid, az egyéni igényekhez igazodó gyakorlatsorokat állít össze, végigvezet a feladatokon, segít követni a fejlődést, és a pihenőnapokat is a fenntartható mozgásrutin részének tekinti.

Az alkalmazás nem egyetlen, mindenkinek azonos edzéstervet kínál: figyelembe veszi a napi edzések időkeretét, a fókuszba helyezett testtájakat, a kedvelt mozgásformákat és az otthon elérhető eszközöket. A felhasználó a gyakorlatokat megismerheti, a napi terveket személyre szabhatja, és a gyakorlattárat saját gyakorlatokkal bővítheti.

> **Platform:** Android · **Technológia:** .NET 10 / .NET MAUI · **Forrásverzió:** 1.0.0-beta.8 · **Felület nyelve:** magyar / English

## Mozdulj! 1.0.0-beta.8

**[Letölthető aláírt Android APK-k és kiadási megjegyzések](https://github.com/merthb/Mozdulj-app/releases)**

A beta.8 javított Android-verziókódja **42** (a korábbi beta.8 kódja 41). A megjelenített verzió továbbra is 1.0.0-beta.8; a meglévő Release APK-ja frissül. A kiadás a sikeres, aláírás-ellenőrzött master build után automatikusan jelenik meg a Releases oldalon. Az alkalmazásazonosító változatlan: `hu.mozdulj.preview`.

**A beta.8 javításai (42-es build):**

- A napváltási választó kizárólag 00:00–03:00 közötti percpontokat kínál.
- Relaxáció előtt alkalmanként választható vezetett hanganyag (magyarul), saját lista vagy csend, a lista és alapértelmezés megőrzésével.
- A főmenü egysoros, méretezett feliratai és a gyakorlatszerkesztő alsó vezérlősávja javítva.

**A korábbi beta.8 javításai (41-es build):**

- A profilbeállítások csempéi valódi natív gombokkal nyithatók meg.
- A gyakorlattár teljes kereső- és szűrőpanelje összecsukható, alapértelmezetten csukott; a keresési feltételek megmaradnak.
- A gyakorlat adatlapján a kiinduló helyzetet a végrehajtás, majd a fontos tudnivalók követik.

**A beta.7-től örökölt főbb újdonságok:**

- Három lapozható napi ajánlat (10/15/20 perc), módosítható anatómiai fókusz, szigorú blokk- és testtájazonos csere, kért gyakorlatok.
- Kompakt profil, külön beállítási aloldalak, opcionális becenév és heti cél, másolható alkalmazásadatok.
- Egyénileg állítható napváltás (00:00–03:00), a futó edzés jóváírása a kezdőnaphoz tartozik; a félretett és háttérbe került edzés csak az eredeti edzésnapon folytatható.
- Pass rendszer, fokozatos szintlépések, áttekinthető jutalmak és részletesebb napló.
- Magyar vezetett relaxáció Székesvári Melindával (10:29), saját helyi zenék vagy csend; a YouTube Music integráció megszűnt.
- Mentési tranzakciók, visszaállítás és a megszakított edzés állapotának megőrzése; új regressziós ellenőrzések.
- A v66-os, 269 elemes, kétnyelvű, írásvédett alapkatalógus és az animált 3D útmutató megmarad.

**Frissítés:** készíts teljes adatmentést, majd az új APK-t a meglévő alkalmazásra telepítsd. Ne távolítsd el előtte. Az azonos alkalmazásazonosító, aláírás és megfelelő verziókód szükséges a frissítéshez.

Ez továbbra is Android béta; az automatikus build és regressziós tesztek nem helyettesítik a készülékes ellenőrzést.

## Mire használható?

- **Napi átmozgatásra:** néhány perces, otthon is elvégezhető mozgásprogramokhoz.
- **Személyre szabott edzéshez:** kiválasztott testtájak, célok, mozgástípusok és elérhető eszközök szerint.
- **Mobilizálásra, nyújtásra és erősítésre:** bemelegítéssel, fő gyakorlati résszel és levezetéssel.
- **Gyakorlatok megismerésére:** részletes szöveges útmutatóval, gyakori hibákkal, biztonsági megjegyzésekkel és 3D szemléltetéssel.
- **Rutinépítésre:** opcionális heti célokkal, teljesítési naplóval, pontokkal, szintekkel, jelvényekkel és mozgássorozatokkal.
- **Tudatos regenerációra:** vezetett relaxációval, amely a pihenőnapokon is segíthet megőrizni a mozgássorozatot.

A Mozdulj! elsősorban az önálló, otthoni gyakorlást támogatja. A gyakorlatok és 3D ábrák tájékoztató jellegűek; nem helyettesítik az orvosi, gyógytornászi vagy edzői útmutatást.

## Az alkalmazás fő részei

Az Androidon felül elhelyezett navigáció öt területre osztja a funkciókat. A főmenüpontok között csak a menüsávval lehet váltani; az edzéskártyák külön lapozhatók:

| Menüpont | Feladata |
| --- | --- |
| **Ma** | A napi három gyakorlatsor, a regenerációs lehetőség és az aktuális haladás áttekintése. |
| **Tár** | A gyakorlatok keresése, szűrése, megtekintése, ki-/bekapcsolása és saját gyakorlatok szerkesztése. |
| **Célok** | Heti célok, XP, szintek, mozgássorozat, havi kihívások és jelvények. |
| **Napló** | Korábbi edzések és regenerációk, aktív napok, mozgásidő és havi összesítések. |
| **Profil** | Nyelv, megjelenés, edzésbeállítások, személyes preferenciák, eszközök, értesítések és adatmentés. |

## 1. Első indítás és személyre szabás

Az első használatkor az alkalmazás magyar vagy angol nyelvválasztót jelenít meg, majd bekéri a mozgástervezéshez szükséges alapbeállításokat. A napi tervek és a havi célok ezek mentése után állnak össze. A beállítások később a Profilban módosíthatók.

A Profil főoldalán opcionális becenév, illetve az Edzésbeállítások, Hangok és értesítések, Megjelenés, Mentés és visszaállítás, Alkalmazásadatok és útmutató érhető el. Az alkalmazásadatok a tényleges verziót, belső verziókódot, alkalmazásazonosítót és katalógusverziót mutatják; a hibajelentéshez személyes adatok nélkül másolhatók.

### Nyelv

A **Profil** jobb felső sarkában lévő zászlós nyelvválasztóval bármikor váltható a magyar és az angol felület. A nyelvválasztás független a telefon rendszernyelvétől, és frissítéskor megmarad. A korábbi, kizárólag magyar változatból frissítve a magyar marad az alapértelmezett nyelv. A gyári gyakorlatnevek, leírások, kategóriák, testtájak, eszközök és a 3D útmutató feliratai a kiválasztott nyelven jelennek meg.

### Megjelenés és akadálymentesség

A **Profil → Megjelenés** részen világos vagy grafitszürke sötét téma választható, és mindkettőhöz külön **magas kontraszt** kapcsolható. A választás az alkalmazás újraindításakor is megmarad. A natív felületek követik a készülék betűméret-beállítását; nagy betűknél a legtöbb központi vezérlő automatikusan több helyet kaphat. A navigáció feliratai a rendelkezésre álló helyhez igazodnak.

### Állítható paraméterek

| Beállítás | Lehetőségek és szerep |
| --- | --- |
| **Preferált edzésidő** | 10, 15 vagy 20 perc; a kezdőlapon elsőként megjelenő kártyát határozza meg. |
| **Napváltás** | 00:00–03:00, alapértelmezésben éjfél, a telefon helyi ideje szerint. |
| **Heti mozgáscél** | Opcionális, alapból kikapcsolt; 1–7 aktív nap hetente. |
| **Fókusztesttájak** | Azok a területek, amelyekre a felhasználó több figyelmet szeretne fordítani. |
| **Kedvelt mozgástípusok** | Például mobilizálás, nyújtás, erősítés, egyensúly, átmozgatás vagy légzőgyakorlat. |
| **Elérhető eszközök** | Az otthon ténylegesen rendelkezésre álló felszerelés. |
| **Hangok** | Visszaszámlálási hangjelzések és relaxációs hanganyag beállítása. |
| **Napi emlékeztető** | Bekapcsolható értesítés, szabadon beállított időponttal. |

A többszörös választások **kompakt, kijelölhető gombokkal** működnek. Ugyanarra az elemre újra koppintva a kijelölés megszüntethető. A testtájak csoportosított választóban szerepelnek: **Felsőtest**, **Alsótest**, valamint önálló **Teljes test** lehetőség. A csoportokon belüli „Mind” vezérlővel egyszerre több elem is kijelölhető.

A besorolás alapelve, hogy a derék, a has és a mellkas a felsőtesthez; a medence, a csípő, az ágyék és a lábak az alsótesthez tartoznak. A gyakorlatokhoz a rögzített, kétnyelvű testtájlistából választhatók fő testtájak és részletes testrészek; szabad szöveges új testtáj nem vehető fel.

Ha egy profilbeállítás az edzéstervet is érinti, az alkalmazás felajánlja, hogy a még el nem kezdett napi tervekre rögtön, vagy csak a következő naptól legyen hatással. A már elkezdett vagy lezárt gyakorlatsorokat nem írja felül automatikusan. A folyamatban lévő havi kihívások újratervezéséről külön lehet dönteni.

## 2. Napi gyakorlatsorok

Minden nap három, lapozható gyakorlatsor a cél: **10, 15 és 20 perc**, lehetőség szerint különböző anatómiai fókuszokkal. Az edzéskártyák a becsült időt is mutatják. A profilban preferált idő csak a kezdőkártya helyét határozza meg.

Az edzés egy fő testtájra és legfeljebb két kapcsolódó testtájra fókuszál. Indítás előtt csak ténylegesen összeállítható kombinációk választhatók. Ha a preferált testtájakhoz kevés megfelelő gyakorlat érhető el, a rendszer más területekkel próbálkozik; ha az időkeret nem tölthető ki, rövidebb, összefüggő programot kínálhat.

A tervek nem véletlenszerű gyakorlatlisták. A tervező figyelembe veszi többek között:

- a célidőt, fókusztesttájakat és preferált mozgásformákat;
- a gyakorlatokhoz szükséges eszközöket és azok elérhetőségét;
- a mozgásfázisok egymásra épülését és a célzott testtájak kapcsolatát;
- a korábban elvégzett feladatokat, hogy a gyakorlás változatos maradjon;
- a kedvenceket és a kifejezetten kért gyakorlatokat;
- a több irányban, illetve mindkét oldalon végzendő mozgások céljait.

### Bemelegítés, edzés, levezetés

A gyakorlatsorok **három blokkra** épülnek. Az edzés terheléséhez igazodó bemelegítés előkészíti a mozgást, a levezetés pedig az érintett területek fokozatos megnyugtatását szolgálja. A rendszer nem tölt fel mindenáron egy időkeretet oda nem illő feladatokkal: a mozgásanyag összhangja elsőbbséget élvez a névleges percszám pontos kitöltésével szemben.

### A gyakorlatsor testreszabása indítás előtt

Az előnézetben a felhasználó:

- **megnyithatja a gyakorlat részleteit** a gyakorlat sorára koppintva;
- **másik gyakorlatra cserélhet** egy feladatot a Csere gombbal, azonos blokkhoz és testtájhoz illő alternatívára;
- **kötelező gyakorlatokat jelölhet ki**, amelyek köré a rendszer újraösszeállítja a még el nem kezdett tervet;
- az egyes gyakorlatok melletti kompakt **↑ / ↓ gombokkal egy-egy pozícióval feljebb vagy lejjebb helyezheti** a feladatokat azonos edzésblokkon belül;
- az edzés közben **1 Passért kihagyhat egy gyakorlatot**. A csere és az átrendezés ingyenes; az edzés megszakítása Pass nélkül is elérhető.

A korábban külön jobb és bal oldali alapgyakorlatok összevont, önálló elemekként szerepelnek. Az irányonként megadott idő- vagy ismétléscélokat a lejátszó egymás után kezeli; az összevont gyakorlat egyetlen feladatnak számít a cserénél, átrendezésnél és kihagyásnál. Az adott blokk legelső vagy legutolsó lehetséges helyén a megfelelő nyíl inaktív. Sorrendváltás után a lista igyekszik megőrizni a görgetési pozícióját. A kért gyakorlatok is kihagyhatók az edzés közben Pass használatával. A módosítás nem bonthatja meg a szükséges bemelegítést, edzést vagy levezetést.

A szerkesztés és átrendezés csak **az edzés elindítása előtt** érhető el. A már folyamatban lévő terv megőrződik, nem alakul át váratlanul.

### Gyakorlatsor-állapotok

- **Elérhető:** még nem kezdődött el.
- **Folytatható:** az adott edzésnapon megkezdett, félretett, de még nem lezárt gyakorlatsor.
- **Részben teljesítve:** lezárt edzés, amelyből legalább egy feladat elkészült, de nem az összes.
- **Teljesítve:** legalább egy feladat elkészült, a többi pedig elkészült vagy Pass használatával szabályosan kihagyásra került.
- **Megszakított, korábbi napi edzés:** a naplóban megmarad, de nem folytatható.

Az edzés megszakítható és ugyanazon edzésnapon később folytatható. A már megszerzett XP napváltáskor is megmarad. A lezárás különösen fontos az aktivitási statisztikáknál: önmagában az, hogy egy gyakorlat már elkészült, **még nem teszi aktívvá a napot**, amíg a teljes gyakorlatsor folytatható állapotban van.

## 3. Edzéslejátszó és segítség gyakorlás közben

Az edzéslejátszó feladata, hogy a telefon folyamatos figyelése nélkül is követhető legyen a gyakorlás.

- **Időzített és ismétlésszám-alapú gyakorlatokat** is kezel, irányonkénti célokkal és az oldalak közötti váltással.
- Az első gyakorlat előtt rövid felkészülési visszaszámlálást ad.
- A visszaszámláló **3, 2 és 1 másodpercnél** hangjelzést ad, a **0. másodpercnél** eltérő záróhang szól.
- A gyakorlatok közötti **átvezetési idő** 5–10 másodperc, a gyakorlatsorhoz rendelve.
- Átvezetéskor megjelenik a következő gyakorlat neve és **lépésenkénti útmutatója**.
- Ha a következő feladathoz eszköz szükséges, a felület azt **kiemelten jelzi**.
- A normál edzés **szüneteltethető**. Háttérbe helyezéskor automatikusan megáll az időzítő, visszatéréskor kézzel folytatható ugyanazon edzésnapon. Bezáráskor a mentett állapotból ugyanazon edzésnapon folytatható. Az állapot rendszeres mentése (10 másodperces ellenőrzőpontok és gyakorlatváltások) csökkenti a váratlan leállás miatti adatvesztést.
- Az elvégzett feladatok, az aktívan eltöltött idő és a pontok bekerülnek a helyi előzményekbe.
- A gyakorlatokhoz tartozó 3D útmutató követheti az időzítést és a kiválasztott mozgásirányt; ha egy útvonal nem játszható le a geometriai ellenőrzések mellett, állókép jelenik meg.

A gyakorlatsor egyes feladatainál és a részletes leírásban is látható, hogy az adott mozgáshoz milyen eszköz szükséges. Ha nincs szükség külön felszerelésre, ezt az alkalmazás külön jelzi.

## 4. Gyakorlattár

Az alkalmazás **269 jóváhagyott alapgyakorlatból álló v66-os katalógussal** rendelkezik. Mindegyik gyakorlat magyar és angol leírást, valamint saját szemléltető 3D modellt kapott. Az összevonások során kivont 50 régi definíció külön archívumban marad a történeti adatok kompatibilitásához, nem jelenik meg választható alapgyakorlatként. A gyűjtemény általános átmozgató, mobilizáló, nyújtó, erősítő, egyensúlyfejlesztő, légző és jógából ismert mozdulatokat is tartalmaz.

### Keresés és szűrés

A kereső és minden szűrő közös, alapértelmezetten összecsukott panelen található. A „Keresés és szűrés” gomb jelzi az aktív feltételek számát; összecsukáskor a feltételek megmaradnak, a találatszám látható marad.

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

- név, mozgástípus, érintett testtájak és a megterhelőbb alapgyakorlatok jelölése;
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

A napi edzésektől elkülönítve minden nap elérhető egy regeneráló program. Akkor is használható, ha a napi edzések nem állíthatók össze.

- **Magyar nyelven** elérhető Székesvári Melinda vezetett relaxációja (10:29), offline, egyszeri lejátszással. A Ma oldalon alkalmanként választható a vezetett hanganyag, meglévő saját lista vagy csend; a választás nem írja felül a profilbeállításokat.
- **Angol nyelven** csak saját, helyi hangfájlok választhatók; ezek hiányában a relaxáció csendben is elvégezhető.
- Saját zenével vagy csendben a relaxáció 10:00 hosszúságú. A helyi lejátszási lista rendezhető, bővíthető és törölhető.
- A relaxáció nem szüneteltethető, nem tekerhető és nem tartalmaz kihagyható feladatokat. Kilépéskor, háttérbe helyezéskor vagy alkalmazásbezáráskor a teljes időtartamot újra kell kezdeni. A megszakítás nélkül futó relaxáció átnyúlhat a napváltáson.
- A teljes relaxáció megvédheti a mozgássorozatot, de nem számít aktív edzésnapnak, és nem jár érte XP.

A YouTube Music integráció megszűnt. A korábbi ilyen forrásbeállítások a mentések kompatibilitása érdekében beolvashatók, de a szolgáltatás többé nem használható az alkalmazásból.

## 7. Aktív napok, mozgássorozat és napváltás

### Mitől lesz aktív egy nap?

**Aktív napot csak lezárt alap gyakorlatsor eredményez**, ha legalább egy gyakorlat valóban elkészült.

| Gyakorlatsor állapota | Aktív napot ad? |
| --- | --- |
| Elérhető, még nem kezdődött el | Nem |
| Folyamatban, folytatható | Nem |
| Lezárt, részben teljesített | **Igen**, ha legalább egy gyakorlat elkészült |
| Lezárt, teljesen teljesített | **Igen** |
| Teljes regeneráció | Nem; külön a mozgássorozatot védi |

A már elvégzett gyakorlatok után járó XP ettől függetlenül rögzülhet, de a napi aktivitás és a heti cél csak a gyakorlatsor lezárása után frissül.

### Éjjeli baglyoknak is megfelelő napváltás

A választó csak a 00:00–03:00 tartomány 181 percpontját jeleníti meg; ezen kívüli időpont nem választható.

A napváltás a **Profil → Edzésbeállítások** alatt 00:00 és 03:00 között állítható, alapértelmezetten éjfélkor történik. Az előtérben futó edzést nem szakítja meg: az XP, a teljesítés, a streak és a kihívások jóváírása a kezdés edzésnapjához tartozik. A háttérben szünetelő, félretett vagy bezárással megszakított edzés a következő edzésnapon már nem folytatható; az addigi XP megmarad. A már megnyitott edzésnap nem nyitható vissza a határ későbbre állításával.

### Streak és regenerációs védelem

A mozgássorozat (*streak*) a rendszeres aktivitást követi. Egy kihagyott nap bizonyos feltételek mellett **streak freeze** segítségével védhető meg. A fagyasztások külön gyűjthető erőforrások, készletük korlátozott, és a felhasználó által megszerzett összes XP-t nem csökkentik.

A teljes regeneráció a sorozat megőrzésének másik lehetősége. **Sem a freeze, sem a regeneráció nem növeli a havi aktív napok számát.**

## 8. Motiváció, kihívások és jutalmak

A Mozdulj! többféle, egymást kiegészítő ösztönzőt kínál:

- **XP (tapasztalati pont):** az elvégzett gyakorlatokért járó pont (gyakorlatonként 10 XP, edzésnaponként legfeljebb 150 XP), amelyből hosszú távú fejlődés követhető.
- **Szintek:** az első szintlépéshez 750 XP, minden következőhöz 250 XP-vel több új pont szükséges. Szintlépésenként 1 Pass jár.
- **Streak:** egymáshoz kapcsolódó aktív vagy védett napok sorozata.
- **Pass:** 3 kezdő Pass, jelvényekért 1–5, heti célért 1, havi kihívás fokozataiért 1/2/3 és minden szintlépésért 1 Pass. Egy kihagyás 1 Pass; a kihagyott gyakorlat nem ad XP-t. A készlet nem jár le.
- **Streak freeze:** korlátozottan gyűjthető védelem kimaradt napokra.
- **Heti cél (opcionális):** a felhasználó által választott aktív napok száma és teljesítési visszajelzése; kikapcsolva nem befolyásolja az aktivitást, XP-t vagy streaket.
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
| Forrásverzió | **1.0.0-beta.8** |
| Közzétett kiadások | [GitHub Releases](https://github.com/merthb/Mozdulj-app/releases) |
| Android kiadási verzió | **1.0.0-beta.8** · verziókód: **42** |
| Alapkatalógus | v66 · 269 gyakorlat |
| Android alkalmazásazonosító | `hu.mozdulj.preview` |
| Célkeretrendszer | `net10.0-android` |
| Minimum Android API | 24 (Android 7.0) |
| Felhasználói felület | Magyar / English |
| Elsődleges működés | Offline, helyi adattárolással |

### Fejlesztés és futtatás

A forrás Visual Studióban, telepített **.NET 10 SDK**, **.NET MAUI** és **Android workload** mellett nyitható meg és fordítható. Az Android-alkalmazáshoz megfelelő Android SDK, emulátor vagy csatlakoztatott készülék szükséges.

A projekt forráscsomagja **nem azonos egy kész, aláírt és telepíthető APK-val**. A `master` ágra érkező commitok után a **GitHub Actions automatikusan épít és ellenőrzi az aláírt Android APK-t**, amely a sikeres futás `Artifacts` részében található. A sikeres, verzióellenőrzött aláírt buildből külön GitHub pre-release készül, az Actions artifact lejáratától függetlenül.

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
- A kevés engedélyezett gyakorlat, az időkeret és az eszközök miatt előfordulhat, hogy a rendszer nem tud megfelelően összeillő gyakorlatsort előállítani. Ilyenkor a profilbeállításokat érdemes módosítani.
- A heti cél, az aktív napok és a streak **nem azonos fogalmak**: egy végigvitt regeneráció megvédheti a sorozatot, de nem helyettesíti az aktív edzésnapot.
- A személyes adatok helyi tárolása miatt a készülék elvesztése vagy az alkalmazás eltávolítása adatvesztéssel járhat, ha nincs használható mentés.

---

**Mozdulj! — néhány perc tudatos mozgás, a saját tempódban.**
