FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files and restore
COPY src/shared/SharedKernel/SharedKernel.csproj shared/SharedKernel/
COPY src/transactions-service/TransactionsService.Domain/TransactionsService.Domain.csproj transactions-service/TransactionsService.Domain/
COPY src/transactions-service/TransactionsService.Application/TransactionsService.Application.csproj transactions-service/TransactionsService.Application/
COPY src/transactions-service/TransactionsService.Infrastructure/TransactionsService.Infrastructure.csproj transactions-service/TransactionsService.Infrastructure/
COPY src/transactions-service/TransactionsService.API/TransactionsService.API.csproj transactions-service/TransactionsService.API/

RUN dotnet restore transactions-service/TransactionsService.API/TransactionsService.API.csproj

# Copy everything and build
COPY src/shared/ shared/
COPY src/transactions-service/ transactions-service/

RUN dotnet build transactions-service/TransactionsService.API/TransactionsService.API.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish transactions-service/TransactionsService.API/TransactionsService.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TransactionsService.API.dll"]
