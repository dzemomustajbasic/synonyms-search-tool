FROM node:22-alpine AS frontend-build
WORKDIR /app

COPY frontend/package*.json ./frontend/
WORKDIR /app/frontend
RUN npm install

COPY frontend/ /app/frontend/
RUN npm run build


FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend-build
WORKDIR /src

COPY backend/SynonymsSearchTool.Api.csproj ./backend/
RUN dotnet restore ./backend/SynonymsSearchTool.Api.csproj

COPY backend/ ./backend/
WORKDIR /src/backend
RUN dotnet publish SynonymsSearchTool.Api.csproj -c Release -o /app/publish


FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
WORKDIR /app

COPY --from=backend-build /app/publish ./
COPY --from=frontend-build /app/frontend/dist ./wwwroot

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "SynonymsSearchTool.Api.dll"]

