# Interview Coach App

AI-powered Interview Preparation Platform built using .NET, Blazor, ASP.NET Core, and Azure AI.

---

## Features

### Authentication
- User Registration
- Login with JWT Authentication
- Role-based Authorization

### Resume Module
- Upload Resume (PDF/DOCX)
- Resume Parsing
- Resume Score Analysis
- Recent Resume History

### Job Description Matching
- JD Upload/Paste
- Skill Gap Detection
- Match Percentage

### Mock Interview
- Role-based Interview Setup
- AI-generated Questions
- Experience-based Difficulty
- Technical + HR Questions

### AI Feedback
- Communication Feedback
- Technical Accuracy
- Improvement Suggestions
- Interview Scoring

### Dashboard
- Recent Interviews
- Recent Resumes
- Performance Tracking
- Weak Area Identification

---

## Tech Stack

### Frontend
- Blazor WebAssembly
- MudBlazor

### Backend
- ASP.NET Core (.NET 10)
- REST APIs

### Database
- SQLite (Development)
- Azure SQL (Production)

### Authentication
- ASP.NET Identity
- JWT Authentication

### AI Services
- Azure OpenAI
- Azure AI Speech

### Storage
- Azure Blob Storage

### DevOps
- GitHub Actions
- Docker

---

## Project Structure

```text
InterviewCoachApp/
│
├── InterviewCoach.Client
├── InterviewCoach.Server
├── InterviewCoach.Shared
├── InterviewCoach.sln
