FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY DockerKubernetesProject/DockerKubernetesProject.csproj DockerKubernetesProject/
RUN dotnet restore DockerKubernetesProject/DockerKubernetesProject.csproj
COPY . .
RUN dotnet publish DockerKubernetesProject/DockerKubernetesProject.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "DockerKubernetesProject.dll"]
