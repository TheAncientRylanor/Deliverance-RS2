FROM mcr.microsoft.com/dotnet/sdk:9.0.306 AS build
WORKDIR /src
COPY Deliverance.Model/Deliverance.Model.csproj Deliverance.Model/
COPY Deliverance.Services/Deliverance.Services.csproj Deliverance.Services/
COPY Deliverance.Worker/Deliverance.Worker.csproj Deliverance.Worker/
RUN dotnet restore Deliverance.Worker/Deliverance.Worker.csproj
COPY Deliverance.Model/ Deliverance.Model/
COPY Deliverance.Services/ Deliverance.Services/
COPY Deliverance.Worker/ Deliverance.Worker/
RUN dotnet publish Deliverance.Worker/Deliverance.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0.10
WORKDIR /app
COPY --from=build /app .
ENTRYPOINT ["dotnet", "Deliverance.Worker.dll"]
