
# EbaySearch Containerized Application

This repository contains the code for the EbaySearch solution, which consists of an API and a client (Blazor WebAssembly) hosted in a single Docker container. This README explains how to build, run, and push the Docker image to Azure Container Registry (ACR), and how to deploy it to an Azure Web App for Containers.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Ensure Docker Buildx is enabled)
- [Azure CLI](https://docs.microsoft.com/en-us/cli/azure/install-azure-cli) (for pushing to ACR)
- An [Azure Container Registry (ACR)](https://learn.microsoft.com/en-us/azure/container-registry/container-registry-get-started-portal) set up in your Azure subscription.

## Project Structure

```
/EbaySearch.Api/       - ASP.NET Core API (also serves the client)
/EbaySearch.Client/    - Blazor WebAssembly client project
/Dockerfile            - Dockerfile to build the combined image
/blazor.sln            - The solution file
```

## Dockerfile

A multi-stage Dockerfile is provided at the root of the repository. It builds and publishes the solution, then creates a runtime image that listens on port 80.

## Building the Docker Image Locally

Since you’re building on a Mac Silicon machine, use Docker Buildx to target the `linux/amd64` platform:
### Production

```bash
docker buildx create --use
docker buildx build --platform linux/amd64 -t ebaysearch:latest . --load
```
### Dev/Locally 
```bash
docker buildx create --use
docker buildx build --platform linux/amd64 -f Dockerfile.dev -t ebaysearch:latest . --load
```

## Running the Docker Container Locally

```bash
docker run -d -p 8080:80 --name ebaysearch ebaysearch:latest
```

Check logs:

```bash
docker logs ebaysearch
```

## Pushing the Docker Image to Azure Container Registry (ACR)

Login, tag, and push:

```bash
az login
az acr login --name myebaysearchregistry
docker tag ebaysearch:latest myebaysearchregistry.azurecr.io/ebaysearch:latest
docker push myebaysearchregistry.azurecr.io/ebaysearch:latest
```

## Deploying to Azure App Service for Containers

Create and configure a Web App, select your image from ACR, and use Managed Identity for authentication.

## Troubleshooting

Check Azure Log Stream and container logs for troubleshooting.

## Summary

- Build using Docker Buildx.
- Run locally for testing.
- Push to ACR.
- Deploy to Azure Web App.

Happy coding and deploying!

---

## Persistent Database with Azure Files

To prevent data loss during deployments, the SQLite database (`app.db`) is hosted on an Azure Storage Account file share and mounted to `/app/database` in the container.

### Step 1: Create an Azure Storage Account
- **Login to Azure Portal:** [Azure Portal](https://portal.azure.com/).
- **Create a Storage Account:**  
  Navigate to **Create a resource → Storage → Storage account** and fill in the required details (resource group, account name, location, etc.). Click **Create**.

### Step 2: Create an Azure File Share
- **Navigate to File Shares:**  
  In your Storage Account, select **File shares** from the sidebar.
- **Create a File Share:**  
  Click **+ File share**, give it a name (e.g., `appdbshare`), set a quota (e.g., 10 GB), and click **Create**.

### Step 3: Upload Your `app.db` File
- **Access Your File Share:**  
  Click on the file share (`appdbshare`).
- **Upload the Database File:**  
  Click **Upload**, select your local `app.db` file, and complete the upload.

### Step 4: Configure Azure Web App Path Mapping
- **Go to Your Azure Web App:**  
  In the Azure Portal, navigate to your Azure Web App.
- **Open Configuration/Path Mappings:**  
  In the left menu, select **Configuration** (or **Path mappings/Storage mounts**).
- **Add a New Storage Mount:**
  - **Name:** `appdbmount` (or your preferred name)
  - **Storage Type:** Azure Files
  - **Storage Account Name:** *Your Storage Account name*
  - **File Share:** `appdbshare`
  - **Mount Path:** `/app/database`
- **Save** the configuration changes.


### Step 5: Restart Your Azure Web App
- **Restart the App:**  
  From the **Overview** tab in the Azure Portal, click **Restart** to apply the new storage mount.

### Step 6: Verify the Mount (Optional)
- **Connect via SSH:**  
  Use the Azure CLI to connect directly to your application container:
  ```bash
  az webapp ssh -n <YourWebAppName> -g <ResourceGroupName>
  ```
- **Check the Mounted Directory:**
  ```bash
  cd /app/database
  ls -la
  ```
  You should see the `app.db` file listed, confirming the mount is working.

---

By following these steps, your `app.db` file will be stored persistently on an Azure Files share and available at `/app/database` in your container, ensuring data persistence across deployments.
