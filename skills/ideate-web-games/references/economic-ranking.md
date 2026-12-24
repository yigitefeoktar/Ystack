# Economic Ranking

## Visibility rule

Use this framework internally during the default shortlist. Do not show scores, estimates, burdens, research notes, or ranking lenses unless the user asks for deeper analysis or selects an idea. The visible response must remain a numbered list of concrete game ideas.

## Objective

Optimize for:

```text
expected long-term portfolio profit per development week
=
(
  probability of monetized success x expected lifetime value if successful
  - launch, hosting, content, server, and maintenance costs
  + reusable-foundation value
  + information value
)
/ total development time
```

Use the formula as a reasoning model, not a promise. When revenue and success probabilities are unknown, rank relative opportunities using explicit proxies, ranges, and confidence.

## Apply hard gates first

A finalist must pass every gate or clearly state why it remains unknown:

1. **Distinct experience:** The objective, repeated decisions, match development, or success conditions differ meaningfully from existing games.
2. **Clear hook:** A player can understand the premise in one sentence and begin meaningful play quickly.
3. **Decision depth:** The mechanic creates choices or skill development, not only spectacle or numerical escalation.
4. **PC and mobile viability:** Controls, readability, layout, and performance have credible implementations on both.
5. **Content feasibility:** The loop does not require an uneconomical amount of handmade content.
6. **Cheap testability:** The defining uncertainty can be tested within the stated prototype budget.
7. **Platform viability:** The concept can satisfy current CrazyGames originality, technical, gameplay, and content requirements.
8. **Operational viability:** Networking, moderation, population, backend, and live-ops dependencies fit the user's tolerance.

Reject a failed idea. Mark an unsupported gate `unknown`, reduce confidence, and design a test. Do not turn `unknown` into `pass` through optimism.

## Limit market research

For an ordinary shortlist, use at most two focused search batches: one for time-sensitive platform constraints when needed and one for the closest neighbours of likely finalists. Stop after identifying obvious originality conflicts. Do not perform an exhaustive catalogue survey before showing ideas.

## Score only surviving finalists internally

Score each benefit from 1 to 5 and provide a one-sentence basis:

- `development_efficiency`: polished release value per day, not raw coding speed.
- `engagement_potential`: clarity, session depth, progression, replay, and return hooks.
- `market_fit`: evidence that the audience may want the experience without assuming demand.
- `distinctiveness`: player-visible separation from existing games and portfolio titles.
- `monetization_fit`: natural breaks and optional rewarded value that do not damage play.
- `foundation_value`: reuse now plus systems made reusable for future releases.
- `mobile_fit`: control simplicity, readability, performance, and short-session compatibility.

Record these burdens separately as `low`, `medium`, `high`, or `unknown`:

- content burden
- technical risk
- operating and maintenance risk
- multiplayer population risk
- market uncertainty

Do not collapse the result into a fake revenue forecast. If an aggregate score is useful, label it a heuristic and retain every component.

## Use estimate ranges

Give `min`, `max`, `confidence`, and `basis` for:

- prototype days
- polished release days
- foundation reuse percentage
- recurring maintenance hours per month, when relevant

Use `low`, `medium`, or `high` confidence. Base confidence on comparable work, repository inspection, or actual portfolio data. A narrow unsupported range is worse than a wide honest one.

## Rank through several lenses after selection or on request

Always identify:

- best expected return per development week
- fastest useful experiment
- highest upside
- best reusable foundation investment
- primary recommendation
- fallback recommendation

These may be different candidates. Explain the tradeoff rather than forcing one number to answer every question.

## Define the cheapest disproof test

For each finalist, state:

- the largest uncertainty
- the smallest playable experiment
- evidence to observe
- continue threshold
- revise signal
- kill or merge condition
- maximum experiment time

Prefer observable player behavior over asking whether an idea sounds fun. Examples include completing repeated rounds, understanding the goal unaided, choosing between strategies, voluntarily replaying, or using the defining mechanic instead of ignoring it.
