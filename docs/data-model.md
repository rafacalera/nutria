# Data model

The plan is the repeating template. The log is what happened on each date, with its own copy of targets, calories, and macros.

```mermaid
erDiagram
  User ||--o{ Consent : has
  User ||--o{ Profile : has
  User ||--o{ Plan : has
  User ||--o{ DayLog : has
  User ||--o{ ChatMessage : has
  Profile ||--o{ Plan : generates
  Plan ||--|{ PlanDay : has
  PlanDay ||--o{ PlanMeal : has
  PlanMeal ||--o{ PlanItem : has
  Plan ||--o{ DayLog : opens
  DayLog ||--o{ MealLog : has
  DayLog ||--o{ WaterLog : has
  MealLog ||--o{ ItemLog : has
  PlanMeal |o--o{ MealLog : originates
  PlanItem |o--o{ ItemLog : originates
  Food ||--o{ PlanItem : "used in"
  Food ||--o{ ItemLog : "used in"
  Food ||--o{ HouseholdMeasure : has
```

## Documents

Marten stores each aggregate as one JSON document, always loaded and saved as a whole.

| Document | Contains |
|---|---|
| `User` | `Consent` |
| `Profile` | |
| `Plan` | `PlanDay`, `PlanMeal`, `PlanItem` |
| `DayLog` | `MealLog`, `ItemLog`, `WaterLog` |
| `ChatMessage` | |
| `Food` | `HouseholdMeasure` |

Documents reference each other by id, and foods by their fixed code. The database does not enforce these references.

## Fields

| Entity | Fields |
|---|---|
| `User` | name, email |
| `Consent` | text version, accepted at, revoked at |
| `Profile` | sex, birth date, height, weight, goal, activity, restrictions, meals per day (2 to 6), created at |
| `Plan` | type (daily or weekly), status (proposal, active, or closed), valid from, valid until, calorie, macro, and water targets, provider, model, and prompt |
| `PlanDay` | position in the week, empty for a daily plan |
| `PlanMeal` | slot (such as breakfast or lunch), name, time, calorie and macro targets |
| `PlanItem` | portion |
| `DayLog` | date, plan valid on that date, copy of the targets |
| `MealLog` | plan meal and slot, if any, name, time, status (pending, done, or skipped), origin (plan or off-plan) |
| `ItemLog` | planned portion, actual portion, eaten or not, plan item if any |
| `WaterLog` | amount in ml, time |
| `ChatMessage` | author, text, suggested swap, provider, model, and prompt |
| `Food` | fixed code, name, group, calories and macros per 100 g or ml, allergens, active or retired, source, seed version |
| `HouseholdMeasure` | name, equivalent in g or ml |

- `DayLog` is unique per user and date, enforced by a unique index.
- `Profile` keeps history: each change creates a record.
- A portion is a copy of the food at that moment: code, name, group, household measure, quantity, amount in g or ml, calories, and macros. A later change to the food does not alter it.
- Deleting the account erases every document of the user for good. Nothing is only marked as deleted.
