# Gestion d’une clinique

Application pédagogique en **C# et ASP.NET Core Razor Pages (.NET 8)**.

## Cahier des charges succinct

**Objectif** — Centraliser les patients, les médecins et la planification des consultations.

**Fonctions réalisées**

- Tableau de bord avec planning du jour par médecin et par heure, prochains rendez-vous et compteurs.
- Calendrier de la semaine par médecin, avec planification à partir d’un créneau libre.
- Statistiques des rendez-vous par semaine, par médecin et par statut.
- Ajout, consultation, modification et suppression des patients et médecins. La suppression est refusée tant que des rendez-vous sont planifiés.
- Planification et annulation des rendez-vous, avec contrôle du créneau du médecin.
- Recherche d’un patient par nom ou téléphone.
- Trois rôles (administrateur, secrétaire, médecin) avec des droits différents, et gestion des comptes par l’administrateur.
- Changement de son propre mot de passe.
- Connexion par nom d’utilisateur et mot de passe, déconnexion et pages protégées.
- Enregistrement d’une consultation par le médecin : observations, diagnostic, conseils et ordonnance.
- Historique des consultations d’un patient et ordonnance imprimable au format A4.
- Conservation des données dans une base SQLite.

**Périmètre** — Prototype scolaire avec données fictives. La facturation n’est pas incluse. Les ordonnances imprimées n’ont aucune valeur médicale. Ne pas utiliser de données réelles.

**Technologies** — C#, .NET 8, Razor Pages, Entity Framework Core 8, SQLite, HTML et CSS. Le modèle `Personne` factorise les propriétés de `Patient` et `Medecin`. La classe `CliniqueContext` relie les classes C# aux tables de la base. Les pages reçoivent des listes génériques (`List<T>`). Les erreurs de saisie et les conflits de créneau sont signalés dans les formulaires.

## Conception UML

```mermaid
classDiagram
    Personne <|-- Patient
    Personne <|-- Medecin
    Patient "1" --> "0..*" RendezVous
    Medecin "1" --> "0..*" RendezVous
    class Personne {
      int Id
      string Nom
      string Prenom
    }
    class Patient {
      DateTime DateNaissance
      string Telephone
    }
    class Medecin {
      string Specialite
    }
    class RendezVous {
      int Id
      int PatientId
      int MedecinId
      DateTime Date
      string Motif
      string Statut
    }
    RendezVous "1" --> "0..1" Consultation
    Consultation "1" *-- "0..*" LigneOrdonnance
    class Consultation {
      int Id
      int RendezVousId
      string Observations
      string Diagnostic
      string Conseils
      DateTime EnregistreeLe
      DateTime ModifieeLe
    }
    class LigneOrdonnance {
      int Id
      int ConsultationId
      string Medicament
      string Posologie
      string Duree
    }
    Utilisateur "0..*" --> "0..1" Medecin
    class Utilisateur {
      string Nom
      string MotDePasseHache
      string Role
      int MedecinId
      string Jeton
    }
```

L’administrateur gère les comptes, les médecins, les patients et les rendez-vous. La secrétaire ajoute et modifie les patients, planifie et annule les consultations. Le médecin consulte ses rendez-vous et ses patients, enregistre les consultations et imprime ses ordonnances. Les pages Razor utilisent `CliniqueStore` pour lire et enregistrer les données.

## Connexion et rôles

Comptes de démonstration :

| Utilisateur | Mot de passe | Rôle |
|---|---|---|
| `admin` | `Clinique2026!` | Administrateur |
| `secretaire` | `Secretaire2026!` | Secrétaire |
| `medecin` | `Medecin2026!` | Médecin, lié au premier médecin de la liste |

| Rôle | Patients | Médecins | Rendez-vous | Dossiers médicaux | Utilisateurs |
|---|---|---|---|---|---|
| Administrateur | Ajouter, modifier, supprimer | Ajouter, modifier, supprimer | Planifier, annuler | Aucun accès | Gérer les comptes |
| Secrétaire | Ajouter, modifier | Consulter | Planifier, annuler | Aucun accès | Aucun accès |
| Médecin | Consulter ses patients | Consulter | Consulter les siens | Consultations et ordonnances | Aucun accès |

Les droits sont vérifiés sur le serveur, à l’ouverture des pages et à chaque envoi de formulaire. Les règles sont réunies dans `Services/Acces.cs`. Une action interdite mène à la page « Accès refusé ». Chaque rôle a sa couleur dans l’interface.

Les comptes de démonstration sont créés au premier démarrage. Seuls les mots de passe hachés figurent dans la base (`PasswordHasher` d’ASP.NET Core). La connexion ouvre une session par cookie de 30 minutes, prolongée pendant l’utilisation. Modifier ou supprimer un compte ferme ses sessions. Il reste toujours au moins un administrateur, et un médecin lié à un compte ne peut pas être supprimé.

Changer les trois mots de passe de démonstration avant toute mise en ligne, depuis « Mon compte » ou la page « Utilisateurs ».

## Consultations et ordonnances

- Le médecin enregistre une consultation à partir d’un de ses rendez-vous, dès le jour prévu. Le rendez-vous passe au statut « Terminé » et ne peut plus être annulé.
- L’onglet « Comptes rendus à écrire » liste ses rendez-vous arrivés sans consultation.
- Le dossier d’un patient est ouvert aux médecins qui ont un rendez-vous non annulé avec lui. Ils y voient toutes ses consultations dans la clinique, y compris celles des autres médecins.
- Seul l’auteur d’une consultation peut la corriger ou imprimer son ordonnance. La date de correction est affichée.
- L’administrateur et la secrétaire voient seulement le statut du rendez-vous, jamais le contenu médical.
- Un patient ou un médecin qui a une consultation enregistrée ne peut pas être supprimé.

## Calendrier et statistiques

- Le calendrier affiche une semaine, du lundi au samedi. Le dimanche apparaît s’il contient un rendez-vous. Les rendez-vous annulés n’y figurent pas.
- L’administrateur et la secrétaire choisissent le médecin affiché. Un clic sur un créneau libre à venir ouvre le formulaire avec le médecin, la date et l’heure déjà remplis.
- Le médecin voit seulement son propre calendrier. L’adresse du calendrier d’un autre médecin mène à « Accès refusé ».
- Les statistiques du tableau de bord couvrent huit semaines : cinq passées, la semaine en cours et deux à venir. Le médecin y voit ses propres rendez-vous, sans le graphique par médecin.
- Les statistiques comptent des rendez-vous et n’utilisent pas le contenu médical. Les calculs sont réunis dans `Services/Statistiques.cs`.
- Les graphiques sont écrits en HTML et CSS, sans bibliothèque : ils s’affichent sans connexion Internet.

## Base de données

Le fichier `Data/clinique.db` est créé au premier démarrage, avec six tables : `Patients`, `Medecins`, `RendezVous`, `Consultations`, `LignesOrdonnance` et `Utilisateurs`. Les clés étrangères empêchent de supprimer une fiche encore utilisée. Le fichier s’ouvre avec DB Browser for SQLite.

Si les anciens fichiers `clinique.json` et `utilisateurs.json` sont dans `Data`, leur contenu est repris une seule fois, à la création de la base. Ils ne sont ni modifiés ni relus ensuite, et servent de sauvegarde.

Pour sauvegarder la base, arrêter l’application, puis copier tout le dossier `Data`.

## Exécution et hébergement local

Installer le SDK .NET 8, puis ouvrir un terminal dans ce dossier. Le premier lancement demande une connexion Internet pour télécharger Entity Framework Core.

```powershell
dotnet run --urls http://localhost:5187
```

Ouvrir http://localhost:5187. Pour réinitialiser la démonstration, arrêter l’application, sauvegarder `Data`, puis supprimer les fichiers `clinique.db*`. La base est recréée à partir des fichiers JSON s’ils sont présents, sinon avec des exemples fictifs.

### Données de démonstration

Arrêter l’application, puis lancer :

```powershell
dotnet run demo
```

La commande ajoute des patients, un médecin, des rendez-vous et des consultations fictifs sur les huit semaines des statistiques. Elle ne modifie ni les fiches, ni les rendez-vous, ni les comptes existants. Avant l’ajout, elle copie la base dans `Data`. La relancer ne crée pas de doublon. La relancer avant une présentation remplit les semaines récentes. Le code est dans `Services/DonneesDemo.cs`.

Pour publier les fichiers de l’application

```powershell
dotnet publish -c Release -o publication
```

Le déploiement sur un serveur partagé et l’usage clinique réel nécessitent une conception adaptée aux données de santé et une gestion des accès. SQLite convient à une démonstration sur une seule instance.

## Vérifications

Compilation .NET réussie. Toutes les pages ont répondu localement pour les trois rôles. Les actions interdites à la secrétaire et au médecin ont été refusées, y compris en envoyant directement les formulaires. La connexion, le refus d’un mauvais mot de passe, la protection des pages et la déconnexion ont été testés. Des ajouts de patient, de médecin et de rendez-vous ont été enregistrés lors du test. La modification et la suppression des patients et des médecins ont été testées, y compris le refus lorsque des rendez-vous sont planifiés ou des consultations enregistrées. La reprise des fichiers JSON a été comparée ligne par ligne avec la base. L’enregistrement, la correction et l’impression d’une consultation ont été testés, ainsi que le refus d’accès aux autres rôles et aux autres médecins. Les chiffres des graphiques ont été comparés à des requêtes SQL sur la base. Le calendrier a été testé pour les trois rôles, y compris le refus du calendrier d’un autre médecin.

## Correspondance avec les supports

Les TP Razor illustrent les pages, la navigation et les formulaires POST. Les TP C# présentent la POO, les tableaux, `ArrayList`, `List<T>`, `Hashtable` et les exceptions. Le projet privilégie `List<T>` pour les données typées. Les tableaux et collections non génériques ne sont pas nécessaires au stockage de cette application.
