FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/backend/Nivora.PhoneAdvisor.Api/", "src/backend/Nivora.PhoneAdvisor.Api/"]
COPY ["src/backend/Nivora.PhoneAdvisor.Application/", "src/backend/Nivora.PhoneAdvisor.Application/"]
COPY ["src/backend/Nivora.PhoneAdvisor.Domain/", "src/backend/Nivora.PhoneAdvisor.Domain/"]
COPY ["src/backend/Nivora.PhoneAdvisor.Infrastructure/", "src/backend/Nivora.PhoneAdvisor.Infrastructure/"]
RUN dotnet restore "src/backend/Nivora.PhoneAdvisor.Api/Nivora.PhoneAdvisor.Api.csproj"
RUN dotnet publish "src/backend/Nivora.PhoneAdvisor.Api/Nivora.PhoneAdvisor.Api.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Nivora.PhoneAdvisor.Api.dll"]
