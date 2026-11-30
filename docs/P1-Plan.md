P1 - what it is and how we work on it

WHAT P1 IS
The core of the site: opportunities the user can see, match, save and apply to. All of these are new entities.

GROUPS, in this order

1. Platforms: Platform, UserPlatformConnection. List platforms, list my connections.
2. Opportunities: Opportunity, Client, OpportunitySkill. List with paging, search, filter, sort. Details, recommended, new, stats.
3. Saved: SavedOpportunity. Add, remove, list, check status.
4. Applications: Application. Create, manual create, list, details, update status and notes, stats, delete.
5. Preferences: UserPreferences. Language, theme, notification settings (get, update).
6. Matching: MatchResult. Get match analysis, refresh. Implement the rule-based P1 match score only (skills overlap, level, budget). AI opportunity scoring, provider integration, client intelligence, proposal generation, and assistant chat belong to P2. CV AI extraction remains P3.
7. Dashboard: summary and insights, built from the groups above.

HOW WE WORK, same for each group

1. I write a prompt for Claude: entities, configurations, seed. You paste it.
2. You paste the reply, I review it against the spec before you apply it.
3. Migration: read the Up, then update.
4. DTOs.
5. Endpoints.
6. Test in Swagger, commit.

IMPORTANT

- Real data from Upwork/Freelancer is P3. For P1 we seed fake opportunities so the frontend has data to show.
- Do P1 on its own branch (feature/p1-core), then merge to main after testing.
