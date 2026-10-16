```mermaid
erDiagram
    tenants ||--o{ users : "employs"
    tenants ||--o{ app_roles : "defines"
    tenants ||--o{ doors : "owns"
    tenants ||--o{ events : "records"

    users ||--o{ user_app_roles : "is assigned"
    app_roles ||--o{ user_app_roles : "is assigned to"
    app_roles ||--o{ app_role_doors : "grants"
    doors ||--o{ app_role_doors : "is granted by"
    doors ||--o{ events : "is opened in"
    users ||--o{ events : "opens"
    users ||--|| user_credentials : "logs in with"

    tenants {
        uuid id PK
        varchar(200) name
        timestamptz created_at
    }

    users {
        uuid id PK
        uuid tenant_id FK
        varchar(200) first_name
        varchar(200) last_name
        varchar(32) system_role "Admin | Employee"
        varchar(32) status "Active | Deactivated"
        timestamptz created_at
        timestamptz updated_at
    }

    app_roles {
        uuid id PK
        uuid tenant_id FK "unique with name"
        varchar(200) name "unique per tenant"
        varchar(500) description "nullable"
        timestamptz created_at
    }

    user_app_roles {
        uuid user_id PK, FK
        uuid app_role_id PK, FK
    }

    doors {
        uuid id PK
        uuid tenant_id FK
        varchar(200) name "unique per tenant among live doors"
        varchar(100) lock_id UK "nullable, null until a lock is installed"
        timestamptz deleted_at "nullable, soft delete"
        timestamptz created_at
        timestamptz updated_at
    }

    app_role_doors {
        uuid app_role_id PK, FK
        uuid door_id PK, FK
    }

    events {
        uuid id PK
        timestamptz occurred_at PK "partition key"
        uuid tenant_id FK
        uuid door_id FK
        uuid user_id FK
        varchar(32) outcome "Granted | Denied | Failed"
    }
```