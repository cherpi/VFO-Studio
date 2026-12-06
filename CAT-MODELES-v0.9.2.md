# VFO Studio v0.9.2 — Différences CAT entre FT-891, FT-991A et FTDX3000

Sources : FT-891 CAT OM 1909-C ; FT-991A CAT OM 1711-D ; FTDX3000 CAT OM 2006-D (les trois manuels fournis).
Tout ce qui figure ici est tiré de ces manuels. Les points marqués **(non documenté)** ne le sont pas.

## 1. Identification et fréquence

| Élément | FT-891 | FT-991A | FTDX3000 |
|---|---|---|---|
| Réponse `ID;` | `ID0650;` | `ID0670;` | `ID0462;` |
| `FA` / `FB` | 9 chiffres, 30 kHz – 56 MHz | 9 chiffres, 30 kHz – 470 MHz | **8 chiffres**, 30 kHz – 60 MHz |
| Exemple | `FA014250000;` | `FA014250000;` | `FA14250000;` |
| Modes `MD0` | 1-9, B, C, D (A : « - ») | 1-9, A, B, C, D, **E (C4FM)** | 1-9, A, B, C, D |
| Noms des modes 3 / 7 | CW / CW-R | CW-U / CW-L | CW / CW-R |
| Noms des modes 8 / C / A | DATA-LSB / DATA-USB / – | DATA-LSB / DATA-USB / DATA-FM | PKT-L / PKT-U / PKT-FM |

## 2. Commandes utilisées par les curseurs

| Réglage | FT-891 | FT-991A | FTDX3000 |
|---|---|---|---|
| RF PWR `PC` | 005-100 | 005-100 (50 W max en 144/430 MHz, menus 139/140) | 005-100 |
| MIC `MG` | 000-100 | 000-100 | 000-100 |
| PROC `PL` | 000-100 | 000-100 | 000-100 |
| VOX `VG` | 000-100 | 000-100 | 000-100 |
| DELAY `VD` / `SD` | 0030-3000, pas 10 ms | idem (`VD` dépend du menu 142 VOX SELECT) | idem |
| MONI `ML1` | 000-100 | 000-100 | **001-100** |
| SPEED `KS` | 004-060 | idem | idem |
| PITCH `KP` | 00-75 (300-1050 Hz) | idem | idem |
| SQL `SQ0` | 000-100 | 000-100 | **000-255** |
| RF GAIN `RG0` | **000-030** | **000-255** | **000-255** |
| AF GAIN `AG0` | 000-255 | idem | idem |
| SHIFT `IS` | `IS0`**`1`**`±xxxx;` (P2 = 0 OFF / 1 ON), 0-1200 Hz, pas 20 | `IS0±xxxx;` (**sans P2**), ±1200, pas 20 | `IS0±xxxx;` (**sans P2**), **±1000** (pas non documenté) |
| WIDTH `SH` | `SH0`**`1`**`nn;` (P2 = 0 OFF / 1 ON, nn = 00-21) | `SH0nn;` (**sans P2**), nn = 00-21 | `SH0nn;` (**sans P2**), nn = **00-25** |
| CONTOUR on/off `CO00` | 4 chiffres : 0000 / 0001 | idem | **2 chiffres** : 00 OFF, 01 CONTOUR, 02 APF |
| CONTOUR fréquence `CO01` | 4 chiffres, 0010-3200 Hz | idem | **2 chiffres, 01-40 (× 100 Hz)** |
| APF on/off | `CO02` + 4 chiffres (0000 / 0001) | idem | valeur 02 de `CO00` |
| NB level `NL0` | 000-010 | 000-010 | **000-100** |
| DNR level `RL0` | 01-15 | 01-15 | 01-15 |

## 3. Boutons de filtres

| Bouton | FT-891 | FT-991A | FTDX3000 |
|---|---|---|---|
| NB `NB0` | 0 / 1 | 0 / 1 | **0 / 1 / 2 (2 = large)** |
| DNR `NR0`, Notch auto `BC0`, NARROW `NA0` | 0 / 1 | 0 / 1 | 0 / 1 |
| Notch manuel `BP00` | 000 / 001 | 000 / 001 | 000 / 001 |
| Atténuateur `RA0` | 0 / 1 | 0 / 1 | **0 / 1 (6 dB) / 2 (12 dB) / 3 (18 dB)** |
| Préampli `PA0` | 0 IPO / 1 AMP | **0 IPO / 1 AMP 1 / 2 AMP 2** | **0 IPO / 1 AMP 1 / 2 AMP 2** |
| LCUT / HCUT (menu `EX`) | `EX0601`… 4 chiffres + 2 | `EX041`… 3 chiffres + 2 | `EX048`… 3 chiffres + 2 |

Menus LCUT / HCUT (fréquence : 00 = OFF, 01 et plus = coupure) :

| Mode | FT-891 | FT-991A | FTDX3000 |
|---|---|---|---|
| AM | 0601 / 0603 | 041 / 043 | 048 / 050 |
| CW | 0701 / 0703 | 050 / 052 | 055 / 057 |
| DATA | 0805 / 0807 | 066 / 068 | 071 / 073 |
| RTTY | 1001 / 1003 | 092 / 094 | 089 / 091 |
| SSB | 1101 / 1103 | 102 / 104 | 099 / 101 |

## 4. Bandes `BS`

| Code | FT-891 | FT-991A | FTDX3000 |
|---|---|---|---|
| 00 / 01 | 1,8 / 3,5 | 1,8 / 3,5 | 1,8 / 3,5 |
| 02 | – | 5 MHz | – |
| 03-09 | 7 / 10 / 14 / 18 / 21 / 24,5 / 28 | idem | idem |
| 10 | 50 | 50 | 50 |
| 11 / 12 | GEN / MW | GEN / MW | GEN / – |
| 14-16 | – | AIR / 144 / 430 | – |

## 5. État émission

| | FT-891 | FT-991A | FTDX3000 |
|---|---|---|---|
| Lecture | `RIA;` (A = voyant TX) | `RIA;` (A = voyant TX) | `RI5;` (5 = VFO-A en émission ; pas de code A) |

## 6. Table de largeur `SH`

FT-891 et FT-991A : identiques (SSB étroit codes 1-9, SSB large 9-21, CW large 10-17).
FTDX3000 : SSB large codes 9-25 (jusqu'à 4000 Hz), CW / RTTY large codes 10-16 (500 à 2400 Hz) ;
valeur 00 par défaut : SSB 1500 / 2400, CW 500 / 2400, RTTY-PSK 500 / 2400.

## 7. Points à valider sur le poste réel

1. FTDX3000 : pas du décalage FI (`IS`) non précisé dans le manuel → pas de 20 Hz retenu (compatible avec 10 Hz).
2. FT-991A : le tableau des menus indique « 1 » chiffre pour `DATA HCUT FREQ` (menu 068) alors que les valeurs vont de 00 à 67 : 2 chiffres retenus (probable coquille du manuel).
3. FT-991A : en 144 / 430 MHz, la puissance est limitée à 50 W (menus 139 / 140). Le curseur RF PWR est limité à 50 W dans ces bandes.
4. FTDX3000 : la table d'étalonnage du wattmètre n'est pas dans le manuel CAT ; l'estimation en watts reste indicative.
5. Menus (`EX`) complets (onglet Paramètres) : non portés sur FT-991A / FTDX3000 dans cette version.
6. (v0.9.2) ATU : le comportement exact de `AC002;` n'a été vérifié que dans les manuels, pas sur un poste. À observer : accord lancé ATU OFF (le poste doit l'activer), valeur de `AC;` pendant l'accord (1 ou 2), valeur de `TX;` pendant l'émission de la porteuse (le programme attend `TX;` = 0 pour déclarer l'accord terminé).
7. (v0.9.2) FT-991A : le manuel indique P3 = 2 « Tuning Start / Tuning Stop » : renvoyer `AC002;` pendant un accord l'interrompt. Le programme ne le fait pas (il attend la fin, 20 s au plus), mais le bouton du poste peut interrompre l'accord.
8. (v0.9.2) FTDX3000 : si l'antenne 3 est réglée en réception seule (menu 032 `ANT3 SETTING` = R3/1 ou R3/2), `AN03;` peut être refusé (`?;`). Le menu 031 `ANT SELECT` (BAND / STACK) décide si l'antenne suit la bande. Menu 179 `TUNER SELECT` : INTERNAL pour utiliser l'ATU interne.

## 8. Trames réellement émises par VFO Studio (exemples)

| Action | FT-891 | FT-991A | FTDX3000 |
|---|---|---|---|
| Fréquence VFO A = 14,250 MHz | `FA014250000;` | `FA014250000;` | `FA14250000;` |
| Décalage FI +1000 Hz (IS) | `IS01+1000;` | `IS0+1000;` | `IS0+1000;` |
| Décalage FI −340 Hz (IS) | `IS01-0340;` | `IS0-0340;` | `IS0-0340;` |
| Largeur : code 14 (SH) | `SH0114;` | `SH014;` | `SH014;` |
| CONTOUR activé | `CO000001;` | `CO000001;` | `CO0001;` |
| APF activé | `CO020001;` | `CO020001;` | `CO0002;` |
| CONTOUR 1500 Hz | `CO011500;` | `CO011500;` | `CO0115;` |
| Coupe-bas AM = 05 (EX) | `EX060105;` | `EX04105;` | `EX04805;` |
| Atténuateur 12 dB (RA) | `—` | `—` | `RA02;` |
| Préampli AMP 2 (PA) | `—` | `PA02;` | `PA02;` |
| Lecture état émission | `RIA;` | `TX;` | `TX;` |
| ATU activé (AC) | `—` | `AC001;` | `AC001;` |
| ATU désactivé (AC) | `—` | `AC000;` | `AC000;` |
| Lancer l'accord (AC) | `—` | `AC002;` | `AC002;` |
| Lecture ATU | `—` | `AC;` → `AC001;` | `AC;` → `AC001;` |
| Antenne 2 (AN) | `—` | `—` | `AN02;` |
| Lecture antenne | `—` | `—` | `AN0;` → `AN020;` |

## 9. Correction du FT-891 découverte pendant cette étude

Dans les versions 0.8.15 à 0.8.17, le bouton **CW APF** écrivait `CO20…` (P1 = 2, P2 = 0). Le manuel FT-891
(page 6) définit `CO P1 P2 P3…` avec **P1 = 0 fixe** et **P2 = 2** pour l'APF : la bonne trame est `CO02xxxx;`.
C'est corrigé en 0.9.0. Ce n’était donc pas la commande APF documentée ; le défaut ne concernait que le mode CW (l’APF n’existe qu’en CW).

## 10. Tuner d'antenne interne (ATU) et sélection d'antenne — ajoutés en v0.9.2

Sources : manuel CAT FTDX3000 2006-D (même édition que les autres tableaux) ; manuel CAT FT-991A (commande `AC`, copie publique du manuel — l'édition 1711-D n'a pas été rouverte ligne à ligne).

| Élément | FT-891 | FT-991A | FTDX3000 |
|---|---|---|---|
| ATU (`AC P1 P2 P3;`, P1 = 0 et P2 = 0 fixes) | non porté | P3 : 0 OFF / 1 ON / 2 lancer l'accord | idem |
| Écriture | — | `AC000;` `AC001;` `AC002;` | idem |
| Lecture | — | `AC;` → `AC00x;` | idem |
| Antenne (`AN P1 P2;`, P1 = 0 fixe) | — | — | P2 : 1 = ANT 1, 2 = ANT 2, 3 = ANT 3 |
| Écriture | — | — | `AN01;` `AN02;` `AN03;` |
| Lecture | — | — | `AN0;` → `AN0 P3 P4;` (P3 = antenne, P4 = 0 fixe), ex. `AN020;` |

Interface : panneau à gauche des boutons A → B / B → A / A/B (onglet Pilotage).
- `ATU · ON/OFF` : bascule `AC001;` / `AC000;`, valeur relue (vert = ON). Lu à chaque scrutation : un changement fait sur le poste apparaît à l'écran.
- `Lancer l'accord` : envoie `AC002;` puis attend la fin de l'émission (`TX;` revient à 0, 20 s au maximum), relit l'ATU et inscrit le résultat dans le Journal CAT. Refusé si le poste émet déjà. Le poste émet une porteuse pendant l'accord : antenne ou charge fictive connectée.
- `ANT 1 / ANT 2 / ANT 3` (FTDX3000 seulement) : l'antenne active est en doré ; un clic envoie `AN0n;` et relit.
- Les boutons sont grisés si le poste n'a pas répondu à `AC;` / `AN0;`, pendant une émission et pendant une opération en cours. Mode démo : tout est simulé, rien n'est envoyé.
