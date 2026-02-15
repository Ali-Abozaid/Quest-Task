FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files and restore
COPY src/shared/SharedKernel/SharedKernel.csproj shared/SharedKernel/
COPY src/payments-service/PaymentsService.Domain/PaymentsService.Domain.csproj payments-service/PaymentsService.Domain/
COPY src/payments-service/PaymentsService.Application/PaymentsService.Application.csproj payments-service/PaymentsService.Application/
COPY src/payments-service/PaymentsService.Infrastructure/PaymentsService.Infrastructure.csproj payments-service/PaymentsService.Infrastructure/
COPY src/payments-service/PaymentsService.API/PaymentsService.API.csproj payments-service/PaymentsService.API/

RUN dotnet restore payments-service/PaymentsService.API/PaymentsService.API.csproj

# Copy everything and build
COPY src/shared/ shared/
COPY src/payments-service/ payments-service/

RUN dotnet build payments-service/PaymentsService.API/PaymentsService.API.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish payments-service/PaymentsService.API/PaymentsService.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PaymentsService.API.dll"]
