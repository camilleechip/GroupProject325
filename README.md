# Tabletop Ledger (TTL)

[View Live Application](https://tabletopledger.onrender.com/)

Tabletop Ledger is a web application developed for the BYU-Idaho CSE 325 .NET Software Development course.

**Course:** CSE 325 – .NET Software Development  
**School:** BYU-Idaho  
**Instructor:** Professor Robert Kumar  
**Group:** Wednesday Evening Group – Bolievers  

## Github Repository

[View Repository](https://github.com/camilleechip/GroupProject325)

## Authors

- Trey Bowman
- Drew Breneman
- Gage D'Orlando
- Sierra Evans
- Camille Huggins
- Harrison Merrill

## Overview

Tabletop Ledger is a system-agnostic application designed to help players and Game Masters (GMs) keep track of resources and inventory in tabletop role-playing games.

During a tabletop game, players and GMs often need to keep track of items, shared party inventory, resources, and transactions. Managing these things manually can become difficult, especially as a campaign grows and multiple players are involved.

Tabletop Ledger provides a centralized place to organize campaign inventories, manage items, and keep track of changes. Players can view their inventory and shared party resources, while GMs can manage campaigns, create encounters, and control permissions.

The application is designed to work with different tabletop game systems rather than being limited to one specific game.

## Features
- **Google Authentication:** Users can sign in using their Google accounts.
- **Campaign Management:** Users can create and manage campaigns.
- **Campaign Membership:** Users can belong to campaigns as either a Game Master or member.
- **Character Management:** Users can manage character information associated with their account.
- **Inventory Management:** Players can view and manage their individual inventory and shared party inventory.
- **Encounter Management:** GMs can create encounters and distribute items and resources.
- **Permissions:** Campaign roles determine what users can view and manage.
- **Item Management:** Items can have custom attributes and properties.
- **Live Updates:** Users can receive live updates through the application.
- **Campaign Dashboard:** Users can view their campaigns and navigate between them.

## Scope

The main goal of this project is to provide a simple resource and inventory management system for tabletop games.  

The application focuses on:  

- Organizing users into campaigns.
- Separating GM and player permissions.
- Managing individual and shared inventories.
- Creating and managing encounters.
- Tracking campaign items and resources.
- Managing inventory changes.
- Providing character management.
- Providing live updates.
- Offering a centralized dashboard for campaign management.

## Out of Scope

Tabletop Ledger is not intended to be a complete tabletop game management system.

The application does not aim to include:

- A built-in dice roller.
- A live interface for moving game pieces.
- Built-in chat or messaging.
- A complete catalog of items for every tabletop game system.

## Technologies Used

- **C# / .NET 10:** Main programming language and application framework.
- **ASP.NET Core:** Handles web application functionality.
- **Blazor:** Provides interactive application components.
- **Razor Views:** Used to create the application's user interface.
- **Entity Framework Core:** Handles database access and migrations.
- **PostgreSQL (Neon):** Cloud-hosted database used to store application data.
- **Npgsql:** PostgreSQL provider that allows Entity Framework Core to communicate with PostgreSQL.
- **Google OAuth:** Handles user authentication.
- **Bootstrap / CSS:** Used for application styling and responsive layouts.
- **JavaScript:** Supports additional client-side functionality.
- **Docker:** Used to package the application for deployment.
- **Render:** Cloud hosting and deployment.
- **GitHub Actions:** Automates the deployment workflow.
- **xUnit:** Used for automated application testing.

## File Structure

The project is organized into folders based on their responsibilities.

- **Authorization:** Contains custom authorization handlers and requirements used to manage campaign permissions.
- **Components:** Contains the Blazor application, including layouts, pages, routing, and shared components.
- **Layout:** Contains the main application layout and navigation.
- **Pages:** Contains Blazor pages such as Home and Me.
- **Controllers:** Handles application requests and operations related to accounts, campaigns, inventory, items, and live updates.
- **Data:** Contains the Entity Framework Core database context (LedgerContext).
- **Migrations:** Contains Entity Framework Core migrations used to update the database schema.
- **Models:** Contains classes representing application data, including users, campaigns, characters, items, encounters, inventory, and custom properties.
- **Services:** Contains reusable application logic for campaigns, dashboards, users, and live notifications.
- **Views:** Contains MVC Razor views used for displaying application pages and forms.
- **wwwroot:** Contains static files such as CSS, JavaScript, images, and logos.
- **docs:** Contains project documentation, including diagrams, the Entity Relationship Diagram (ERD), and the project proposal.

Additional project files include the Dockerfile and Render configuration for deployment, application settings, and GitHub Actions workflows.

## Running Locally

**Prerequisites**

- .NET 10 SDK
- Git
- A Neon account or another PostgreSQL database
- A Google Cloud project with OAuth credentials

**Setup**

1. Clone the repository:

    git clone https://github.com/camilleechip/GroupProject325.git
2. Navigate into the project directory:

    cd GroupProject325
3. Configure the required environment variables and application settings.
4. Set up a PostgreSQL database through Neon or another PostgreSQL provider.
5. Add your PostgreSQL connection string to the appropriate environment variable used by the application.
6. Configure your Google OAuth credentials and callback URL.
7. Run the application:

    dotnet run
8. Open the local URL displayed in the terminal.

Note: The application uses Entity Framework Core with Npgsql to communicate with PostgreSQL. Database configuration and Google OAuth credentials must be set up before running the application.

Do not commit environment files containing passwords, database connection strings, OAuth secrets, or other private credentials.

## License

This project is licensed under the MIT License. See the LICENSE file for more information.