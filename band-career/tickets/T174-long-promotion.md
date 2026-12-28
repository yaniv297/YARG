# T174 Long promotion: campaigns that run for months, at home or abroad

> Clicking Promote again and again is "exhausting" (Yaniv, 2026-12-21). One campaign should run for months, or a standing
> monthly budget, and each campaign is domestic or multinational: where its fans land, shown on the map.

See DECISIONS "Fans live somewhere, and a campaign chooses where" (12-21) and "Promotion: channels, objectives and scale".

## The rule

- **A campaign can run up to six months** (1, 2, 4, 8, 13 or 26 weeks), paid up front, a little cheaper a week the longer it
  runs. After its first month it tires its own audience (the same readers see it again), so it is the easy way to keep a record
  pushed, never a cheaper way to buy people.
- **A standing monthly budget** buys the same push again each month until stopped. If the money isn't there it stops by itself
  and the inbox says so: never debt, never money set aside for something else.
- **Domestic or multinational** (press and national publicity; posters are always local, the plugger works the home stations):
  - domestic: the fans it wins live in the home country; national publicity at home runs out of country (NationalAudience)
  - multinational: fewer people a pound (MultinationalReach), but the world to reach: its fans are spread over the countries
    where the scene's listeners are
- **Where every record fan lives** (the map, offers and festivals abroad): those reached by a domestic push or a home station
  live at home. Word of mouth stays at home by how much of the following is at home. Sparks (playlists), videos and
  multinational pushes are anywhere in the world. Saves from before T174 keep all their record fans spread over the world,
  as before.

## Built (Windows, 2026-12-28): the sim side

- `Promotion.Abroad`, `Promotion.Renews`; `Career.Promote/PromoteAlbum(..., weeks, abroad, renews)`, `Career.StopRenewing`,
  `Career.RenewPromotions` each Monday, `Career.ChannelForecast(..., abroad)`.
- `Channels.Lengths` up to 26 weeks, `LengthPrice`, `Own` (a long campaign's own fatigue after week four), `Over`, `Abroad`.
- `SceneFans.HomeShare` (the share of fans elsewhere who live in the home country) and `PlaceElsewhere`; `Listening.HomeFans`.
  Singles and albums place their new fans; `Career.FansKnownIn` spreads home fans over the home country's cities.
- Tuning: `nationalAudience` 150000, `multinationalReach` 0.6, `multinationalAudience` 3, `radioHome` 0.9, `womHome` 0.7.
- Inbox: `MoneyWordTemplates.BudgetStoppedTitle/Body`.
- GigSim: "persona*N" (N times its promotion, 0 = none), "@long" (13-week campaigns), "@abroad" (press and national
  multinational from £3,000); a report section on where the fans live.

## Measured (RoadSim, 5 years, 3 scenes x 10 seeds, 12-28)

Fans at year 5 and money at year 5, median:

| band | promotion spent | fans | money |
|---|---|---|---|
| player, no promotion | 0 | 53k | 373k |
| player | 39k | 65k | 340k |
| player, 13-week campaigns | 34k | 58k | 315k |
| commercial, domestic only | 304k | 86k | 112k |
| commercial, big pushes multinational | 340k | 95k | 139k |

- Modest promotion pays roughly its way (player: +23% fans for £39k, about £33k less money). Heavy promotion keeps buying
  fans at a falling rate and doesn't pay back, as DECISIONS asks (no guaranteed return, diminishing returns in one audience).
- Long campaigns are the convenient option at slightly worse value: the same money spread thin misses the launch weeks, when
  a record spreads best. Burst-at-launch is still the sharp move.
- Multinational pays at big budgets (commercial: +9k fans, +£27k) once the home country is saturated; at small budgets
  domestic is better.
- About 80% of a band's fans now live in its home country (the map no longer scatters most record fans abroad). The first
  gig abroad moved from 0.7 to 1.0 years (median, player): international progress is a little more earned (Yaniv 12-21:
  "too automatic").

## Left for the screens (UI session)

See `C:\dev\for-yaniv\Band Career - T174 promotion for the screens.md`: the domestic/multinational toggle, "every month until I
stop", a Stop button on a standing budget, lengths in months.
