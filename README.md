# AIchat — AI-Assisted Customer Support Platform

A senior capstone project (course I3308) implementing an AI-assisted customer support platform, combining traditional support-ticket workflows with LLM-powered assistance.

**Supervised by Dr. Charbel Rahhal.**

## Tech Stack

- **Backend:** ASP.NET MVC 5, C#
- **Data:** Entity Framework 6, SQL Server
- **AI:** Groq API (LLM-powered chat assistance)
- **Auth/Security:** OTP email verification, Google reCAPTCHA
- **Notifications:** MailKit (email)
- **Voice input:** Web Speech API

## Features

- **Specialty-based agent assignment** — routes support tickets to agents based on domain expertise
- **Agent scheduling** — manages agent availability/shifts
- **AI-assisted chat** — LLM-powered responses via the Groq API to help agents (or users) resolve tickets faster
- **Voice input** — users can speak their queries via the Web Speech API instead of typing
- **OTP email verification** — secures account registration
- **Google reCAPTCHA** — bot/spam protection on forms
- **Satisfaction ratings** — post-resolution feedback collection
- **Email notifications** — automated updates via MailKit

## Project Structure

AIchat/
├── Controllers/ # MVC controllers (User, Manager, Ticket, Agent, etc.)
├── Models/ # Entity Framework data models
├── ViewModel/ # View-specific models (Login, Register, CreateTicket, etc.)
├── Views/ # Razor views, organized by role (User, Manager, AI, Analytics)
├── Data/ # EF DbContext
├── Migrations/ # EF Code-First migrations
├── Scripts/, Content/ # Client-side assets
├── Web.config.example # Configuration template (see Setup)
└── AIchat.sln


## Setup

1. Clone the repo
2. Copy `Web.config.example` to `Web.config`
3. Fill in your own values for:
   - `OpenAI:ApiKey` — your Groq API key
   - `Gmail:Email` / `Gmail:Password` — a Gmail account + app password for MailKit notifications
   - `Recaptcha:SecretKey` / `Recaptcha:SiteKey` — from [Google reCAPTCHA admin](https://www.google.com/recaptcha/admin)
   - `connectionStrings` — point to your own SQL Server instance
4. Run Entity Framework migrations to create the database:

Update-Database

5. Build and run in Visual Studio (IIS Express)

## Notes

- `Web.config` is excluded from version control (`.gitignore`) since it holds live credentials. Only `Web.config.example` (with placeholder values) is committed.
