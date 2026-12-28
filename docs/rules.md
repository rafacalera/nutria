# Calculation and safety rules

Everything here runs in code, never in the AI, except for portion sizes. Targets are rounded to whole numbers, with halves rounded up.

## Calorie target

1. **Basal** = 10 × weight (kg) + 6.25 × height (cm) − 5 × age + offset, where the offset is +5 for men and −161 for women.
2. **Target** = basal × activity × goal, rounded to the nearest 50 kcal.
3. **Minimum:** 1,200 kcal for women and 1,500 kcal for men.

| Activity | Factor |
|---|---|
| Almost no exercise | 1.2 |
| Light, 1 to 3 times a week | 1.375 |
| Moderate, 3 to 5 times a week | 1.55 |
| Intense, 6 or 7 times a week | 1.725 |

| Goal | Factor |
|---|---|
| Lose weight | 0.8 |
| Maintain weight | 1 |
| Gain muscle | 1.1 |
| Eat better | 1 |

Example: woman, 34 years old, 168 cm, 74 kg, light activity, lose weight → 1,600 kcal.

## Macro targets

| Goal | Protein (g per kg of body weight) |
|---|---|
| Lose weight | 1.6 |
| Maintain weight | 1.2 |
| Gain muscle | 1.8 |
| Eat better | 1.2 |

1. **Protein:** the table value, capped at 35% of the calorie target.
2. **Fat:** 28% of the calorie target.
3. **Carbs:** the remaining calories.

Uses 4 kcal per g of protein and carbs, and 9 kcal per g of fat. The example above gives 118 g of protein, 170 g of carbs, and 50 g of fat.

## Meal split

Percentage of the daily calories per meal. Macro targets use the same percentages.

| Meals | Breakfast | Morning snack | Lunch | Afternoon snack | Dinner | Evening snack |
|---|---|---|---|---|---|---|
| 2 | | | 50 | | 50 | |
| 3 | 25 | | 40 | | 35 | |
| 4 | 22 | | 33 | 15 | 30 | |
| 5 | 20 | 10 | 30 | 10 | 30 | |
| 6 | 20 | 10 | 25 | 10 | 25 | 10 |
| Default time | 7:30 | 10:00 | 12:30 | 16:00 | 19:30 | 22:00 |

The user can change the name and time of each meal. Two meals cannot have the same time.

## Plan check

A generated day passes when all of these hold:

| Scope | Value | Tolerance |
|---|---|---|
| Day | Calories | ±5%, never below the minimum |
| Day | Protein | ±10% |
| Day | Carbs and fat | ±15% |
| Meal | Calories | ±15% |

Macros per meal are a reference only and are not checked.

After 3 failed attempts, show an error with a retry button. Any active plan stays valid.

## Portions

The prompt asks for realistic portions. Code only checks that the quantity is positive and that the household measure exists for the food.

## Swaps

- The AI only offers options within 50 kcal of the original item. Code checks this and shows the difference.
- An item goes to the whole plan only when its food and amount today are the same as in the plan. An amount changed for one day never enters the plan.
- Accumulated swaps may take the day off target. The app shows the new total and never blocks.

## Water

At least 35 ml per kg of body weight. Example: 74 kg → 2.6 L.

## Restrictions

Lactose, gluten, peanuts, seafood, meat, and eggs. Forbidden foods are removed before the AI sees the list, and the result is checked again.

When in doubt, the curation is strict: every fish counts as seafood, and oats count as gluten. Traces from the factory are not covered.

## Accepted values

A profile is refused when a value is outside these ranges, which only catch typing mistakes:

| Field | Range |
|---|---|
| Height | 50 to 300 cm |
| Weight | 20 to 500 kg |
| Birth date | within the last 120 years |
| Meals per day | 2 to 6 |

A profile also requires consent to the current text on the use of health data.

## Blocks

No plan is generated when:

- age, height, or weight is missing;
- the person is under 18;
- BMI is below 18.5 and the goal is to lose weight;
- there is no authorization to use health data.

The chat does not assess medical conditions, such as diabetes: it directs the user to a nutritionist or doctor.
