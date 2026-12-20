# Module Catalogue (Sharaf Ouertani)

Livres, auteurs, catégories, exemplaires, avis, livres numériques (lecteur PDF en ligne).

## Première utilisation (important)
Le modèle a changé (5 nouvelles tables). Créez la migration une fois, sur votre branche `feature/catalogue` :

    dotnet ef migrations add AjoutCatalogue -p src/Librairie.Infrastructure -s src/Librairie.Web -o Data/Migrations

Puis lancez `Lancer.bat` : la migration est appliquée et, en développement, 3 livres de démonstration
(mêmes ids 1, 2, 3 que les anciens livres provisoires) sont créés avec leurs exemplaires et un PDF de démo.

## Ce qui a été ajouté
- Domain : `Entities/Catalogue.cs` (Auteur, Categorie, Livre, Exemplaire, Avis, EtatExemplaire)
- Application : `Interfaces/ICatalogueGestion.cs`
- Infrastructure : `CatalogueService` (remplace les deux catalogues provisoires, qui restent dans le projet mais ne sont plus enregistrés),
  `CatalogueGestionService`, `CatalogueConfiguration`, `CatalogueSeeder`
- Web : `LivresController` (public), `LecteurController` (lecture PDF protégée), admin `Livres/Auteurs/Categories/Avis`, client `MesLectures`

## Règles métier
- Papier : vendu si un prix papier existe ; louable s'il a des exemplaires (exemplaires « hors service » exclus du stock).
- Numérique : vendu si prix + PDF ; louable si « louable » coché + PDF.
- On ne peut pas retirer/mettre hors service un exemplaire si tous les restants sont loués.
- Avis : un par client et par livre, réservé aux clients ayant acheté ou loué (`CatalogueGestionService.AvisReserveAuxClients`).
- PDF dans `App_Data/numerique` (hors wwwroot, ignoré par Git), servis seulement à qui possède/loue le livre, ou au personnel.
- Couvertures dans `wwwroot/uploads/couvertures`.

## Fichiers partagés touchés (une ligne à chaque fois)
`AppDbContext.cs` (DbSets), `DependencyInjection.cs` (catalogue réel), `DbSeeder.cs` (appel du seeder démo),
`_NavCatalogue.cshtml`, `_MenuCatalogue.cshtml` (admin + client), `.gitignore` (`App_Data/`).
