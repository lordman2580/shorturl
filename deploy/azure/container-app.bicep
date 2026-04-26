// container-app.bicep — P0 skeleton.
// Real deployment of an Azure Container Apps revision lands in P3.

@description('Container image, e.g. myacr.azurecr.io/shorturl-api:latest')
param image string

@description('Region. Defaults to resource group location.')
param location string = resourceGroup().location

@description('Container Apps environment name')
param envName string = 'shorturl-env'

@description('Container app name')
param appName string = 'shorturl-api'

resource env 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: envName
  location: location
  properties: {}
}

resource app 'Microsoft.App/containerApps@2024-03-01' = {
  name: appName
  location: location
  properties: {
    managedEnvironmentId: env.id
    configuration: {
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
      }
    }
    template: {
      containers: [
        {
          name: 'api'
          image: image
          resources: {
            cpu: json('0.5')
            memory: '1Gi'
          }
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 3
      }
    }
  }
}

output fqdn string = app.properties.configuration.ingress.fqdn
