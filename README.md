# Togolese Association System

The Togo Diaspora Solidarite (TDS) System is a web-based platform designed to streamline the management of a charity organization. It provides tools for managing memberships, campaigns, and contributions, with a modern Blazor WebAssembly frontend and a .NET 8 API backend.

---

## Features

### **Core Features**
1. **Membership Management**
   - Add, update, and manage member details.
   - Track membership status and contributions.
   - Handle unpaid memberships with cleanup functionality.
   - Any paid campaign is always visible in the payment history on each member details page, which clearly shows members who genuinely fulfill their obligations and others who don't.

2. **Campaign Management**
   - Create and manage TDS campaigns.
   - Track contributions made by members to specific campaigns.
   - Log and remove unpaid contributions.
   - **Admin-Only Features:**
     - Only admins can create new campaigns.
     - Admins can remove campaigns that have passed their deadlines.
     - Admins can manage members with unpaid contributions for specific campaigns.
   - **Member Features:**
     - Authenticated members can view their details.
     - Members can view open campaigns and freely select the ones they wish to contribute to.

3. **Authentication and Authorization**
   - Secure login system with claims-based authentication.
   - Role-based access control for managing user permissions.

   **Key Features:**
   1. **Login for Existing Users:**
      - Users can log in using their registered email and password.
      - Upon successful login, a JSON Web Token (JWT) is issued to authenticate subsequent API requests.

   2. **Register for First-Time Users:**
      - New users can register by providing their email, password, and other required details.
      - Passwords are securely hashed and stored using ASP.NET Core Identity.

   3. **Reset Password for Existing Users:**
      - Users can request a password reset link via email.
      - The system generates a secure token for resetting the password, ensuring the process is safe and time-limited.

   4. **Claims-Based Authentication:**
      - The system uses claims (e.g., `member_id`, `Email`) to identify users and personalize their experience.
      - Claims are embedded in the JWT token and validated on each API request.

   5. **Role-Based Access Control:**
      - Different roles (e.g., Admin, Member) are assigned to users to control access to specific features.
      - Role-based policies ensure that only authorized users can perform certain actions.

   6. **Secure Token Management:**
      - JWT tokens are securely stored in the browser's local storage or session storage.
      - Tokens are validated on the server to prevent unauthorized access.

4. **Alerts and Notifications**
   - Display alerts for unpaid memberships, errors, and other events.

5. **Responsive and Interactive UI**
   - Built with Blazor WebAssembly for a modern, single-page application experience.

---

## Technology Stack

### **Frontend**
- **Blazor WebAssembly**: Provides a responsive and interactive user interface.
- **HTML/CSS/JavaScript**: For styling and client-side interactivity.

### **Backend**
- **.NET 8 API**: Handles business logic, data processing, and API endpoints.
- **Entity Framework Core**: For database access and management.

### **Database**
- **SQL Server**: Stores member, campaign, and contribution data.

### **Authentication**
- **Claims-Based Authentication**: Uses claims (e.g., `member_id`) to identify users.

---
