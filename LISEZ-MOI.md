# FT-891 Control 0.4.1

Extraire dans un nouveau dossier, ouvrir FT891Control.csproj dans Visual Studio Community, puis Ctrl+F5. Aucun script PowerShell nécessaire.

La connexion lit la consigne RF et les réglages radio, sans les modifier. En démo, 50 W doivent s’afficher à la connexion. En USB, la valeur est celle du poste. Utilise Lire la puissance si nécessaire ; voir PC; dans le Journal CAT. Le curseur est actif si la lecture a abouti.

Dans Configuration, clique sur Charger tous les paramètres. Ouvre les groupes 03 à 18 pour afficher les résultats. Les nouveaux paramètres sont en lecture seule et présentent les valeurs CAT brutes. AGC et affichage restent éditables. La lecture peut prendre du temps à 4 800 bauds ; elle peut être arrêtée. Les réponses manquantes sont marquées Non lu. La réinitialisation 17-01 n’est ni interrogée ni exécutée. Le mode démo simule uniquement les valeurs déjà prévues pour AGC et affichage.

Référence : Yaesu FT-891 CAT Operation Reference Book, commandes PC et EX. Contrôles statiques effectués ; compilation WPF et test USB à réaliser sous Windows.
