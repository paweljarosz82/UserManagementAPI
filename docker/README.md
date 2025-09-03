# User Management API

This project is a User Management API built with ASP.NET Core. It provides functionality to create, update, retrieve, and delete user records. The API is designed to be simple and efficient, allowing for easy integration into various applications.

## Features

- Create a new user
- Update existing user information
- Retrieve user details by ID
- Delete a user record

## Project Structure

```
UserManagementAPI
├── src
│   └── UserManagementAPI
│       ├── Controllers
│       │   └── UsersController.cs
│       ├── Models
│       │   └── User.cs
│       ├── DTOs
│       │   ├── CreateUserDto.cs
│       │   └── UpdateUserDto.cs
│       ├── Services
│       │   ├── IUserService.cs
│       │   └── UserService.cs
│       ├── Repositories
│       │   ├── IUserRepository.cs
│       │   └── InMemoryUserRepository.cs
│       ├── Data
│       │   └── UserDbContext.cs
│       ├── Program.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── UserManagementAPI.csproj
│       └── Properties
│           └── launchSettings.json
├── tests
│   └── UserManagementAPI.Tests
│       ├── UsersControllerTests.cs
│       ├── UserServiceTests.cs
│       └── UserManagementAPI.Tests.csproj
├── .gitignore
├── docker-compose.yml
└── Dockerfile
```

## Setup Instructions

1. Clone the repository:
   ```
   git clone <repository-url>
   ```

2. Navigate to the project directory:
   ```
   cd UserManagementAPI/src/UserManagementAPI
   ```

3. Restore the dependencies:
   ```
   dotnet restore
   ```

4. Run the application:
   ```
   dotnet run
   ```

5. Access the API at `https://localhost:5001` (or the specified port).

## Usage

- **Create User**: POST `/api/users`
- **Update User**: PUT `/api/users/{id}`
- **Get User**: GET `/api/users/{id}`
- **Delete User**: DELETE `/api/users/{id}`

## Testing

To run the tests, navigate to the `tests/UserManagementAPI.Tests` directory and execute:
```
dotnet test
```

## License

This project is licensed under the MIT License. See the LICENSE file for details.