# Complete Chapter 1

Source: `E1_DoAnTotNghiep.pdf`; original PDF pages 16–20.

<!-- Original PDF page 16; printed page 14 -->

![Original page 16](../images/chapter_1_p016-020/page_016.png)

# **Chapter 1: Problem Context and Existing Systems** 

## **1.1 Problem Context** 

Planning and documenting a trip—whether individually or in a group—involves several interconnected tasks: searching for destinations and places to visit, organizing a day-by-day itinerary, coordinating schedules with companions, and recording photos, notes, or check-ins along the way. After a trip, travelers often want to turn those materials into a structured recap to share with friends or revisit later. 

In practice, these activities are commonly fragmented across separate tools such as note-taking applications, online maps, chat groups, cloud photo albums, and generalpurpose social media. Because planning data and on-trip memories reside in different places, travelers spend extra effort keeping companions aligned during the trip and reconstructing the connection between visited stops and recorded memories afterward. TravelBag addresses this fragmentation by unifying trip planning, role-based collaboration, location-aware trip journaling, and social sharing within a single system. 

## **1.2 Intended Users and Core Problems to Solve** 

## **1.2.1 Intended Users** 

TravelBag is designed for two primary user groups: 

- **Individual travelers** who want to build structured multi-day itineraries, search for places, and maintain a personal record of their journeys. 

- **Travel groups and companions** who co-plan trips, contribute shared memories during a journey, and publish trip recaps socially. 

Within a shared trip, the system distinguishes three collaboration roles: 

- **Trip Owner:** Creates the trip, manages trip metadata, invites companions, assigns or updates member roles, and moderates trip memories. 

- **Trip Editor:** Collaborates on building and updating the day-by-day itinerary and manages stops. 

- **Trip Member:** Views the shared itinerary and contributes personal memories (photos, notes, and check-ins) to the trip journal. 

## **1.2.2 Core Problems to Solve**

<!-- Original PDF page 17; printed page 15 -->

![Original page 17](../images/chapter_1_p016-020/page_017.png)

To support the end-to-end travel lifecycle within one platform, the system must address five main functional problem areas: 

1. **Account, Profile, and Social Connection Management:** Supporting user registration, authenticated sessions, profile updates, and friend connections so travelers can discover companions and share content within a social network. 

2. **Trip and Itinerary Management:** Allowing users to create trips with date ranges and destinations, organize ordered stops across trip days, look up places via external search or enter manual stops, and handle concurrent itinerary edits safely without silent overwrites. 

3. **Shared-Trip Collaboration and Access Control:** Enabling trip owners to invite friends directly or via invitation links, assign roles (Owner, Editor, Member), and enforce ownership and membership permissions consistently at the API layer. 

4. **Trip Memories, Check-ins, and Media Processing:** Letting participants record notes, photos, and location-aware check-ins tied to trips or itinerary stops, while handling image uploads and derived display variants asynchronously so client interactions remain responsive. 

5. **Social Sharing, Feed Ranking, and Notifications:** Allowing travelers to publish selected trip itineraries and photos as social posts, interact through likes, comments, and saves, browse a ranked and diverse feed, apply safety block, and receive timely in-app and optional push notifications. 

# **1.3 Existing Systems and Solution Gap** 

To position TravelBag among existing travel-planning solutions, three representative applications were selected: Wanderlog [1], which focuses on collaborative trip planning; TripIt [2], [3], which organizes bookings into an itinerary; and Polarsteps [4], [5], which records and shares journeys. Table 1.1 compares them with TravelBag using five criteria, based on their official product descriptions. 

<table><tr><th>Criterion</th><th>Wanderlog<br/>[1]</th><th>TripIt [2], [3]</th><th>Polarsteps [4],<br/>[5]</th><th>TravelBag</th></tr></table>

<!-- Original PDF page 18; printed page 16 -->

![Original page 18](../images/chapter_1_p016-020/page_018.png)

<table><tr><th>Itinerary<br/>organization</th><th>Organizes<br/>places into a<br/>trip itinerary.</th><th>Builds an<br/>itinerary from<br/>booking<br/>confirmation<br/>emails.</th><th>Provides an<br/>itinerary builder<br/>with notes and<br/>bookings.</th><th>Manages<br/>days<br/>ordered<br/>notes, and</th><th>dated<br/>with<br/>stops,<br/>times.</th></tr><tr><td>Place and map<br/>support</td><td>Shows<br/>places and<br/>the route<br/>between<br/>them on a<br/>map.</td><td>Not described<br/>in the sources<br/>consulted.</td><td>Shows the<br/>traveled route<br/>on a world map.</td><td>Provides<br/>Places<br/>place<br/>suggestions,<br/>manual</td><td>Google<br/>search,<br/>and<br/>stops.</td></tr><tr><td>Collaboration</td><td>Supports<br/>real-time<br/>planning<br/>with edit or<br/>view-only<br/>permissions.</td><td>Allows people<br/>to be invited<br/>to a trip by<br/>email or link.</td><td>Allows Travel<br/>Buddies to join<br/>a trip and add<br/>photos and<br/>videos.</td><td>Provides<br/>Editor,<br/>Member<br/>through<br/>invitations<br/>links.</td><td>Owner,<br/>and<br/>roles,<br/>direct<br/>or</td></tr><tr><td>Trip<br/>journaling</td><td>Builds a trip<br/>journal from<br/>photos.</td><td>Not described<br/>in the sources<br/>consulted.</td><td>Records the<br/>route<br/>automatically,<br/>with photos and<br/>videos.</td><td>Links<br/>notes, and<br/>ins to<br/>stops<br/>shared</td><td>photos,<br/>check-<br/>itinerary<br/>and a<br/>album.</td></tr><tr><td>Social sharing</td><td>Shares trip<br/>journals and<br/>travel<br/>guides.</td><td>Shares travel<br/>plans by link,<br/>text message,<br/>or email.</td><td>Shares trips<br/>publicly, with<br/>followers only,<br/>or not at all.</td><td>Publishes<br/>posts in a<br/>feed<br/>reactions,<br/>comments,</td><td>trips as<br/>ranked<br/>with<br/>and</td></tr></table>

<!-- Original PDF page 19; printed page 17 -->

![Original page 19](../images/chapter_1_p016-020/page_019.png)

<table><tr><th>itinerary<br/>copying.</th></tr></table>

_Table 1.1: Feature comparison between TravelBag and other systems_ 

Solution Gap: Each of these applications focuses on one part of the travel process: planning, booking organization, or journey recording. TravelBag focuses on  bridging in-trip memory capture (stop-linked check-ins and collaborative albums) directly with social feed discovery. Instead of treating trip planning, journaling, and social posting as disconnected features, TravelBag links the trip domain model to social recaps and separates feed ranking into an independent service capable of scoring, diversity reranking, and cursor-based pagination. 

# **1.4 Objectives and Proposed Approach** 

# **1.4.1 Project Objectives** 

Building on the problem context and solution gap above, this thesis pursues three concrete objectives: 

- **O1 – Requirements Specification:** Analyze the target user workflows and specify functional, non-functional, data, and access-control requirements for an integrated travel-planning and trip-journaling platform. 

- **O2 – System Design and Implementation:** Architect and implement the TravelBag system covering the mobile client, business backend API, social feed ranking service, persistence layer, and asynchronous media/notification workers. 

- **O3 – Functional Verification:** Design and execute requirement-mapped backend tests, frontend verification scripts, and end-to-end user journeys to verify that the implemented system satisfies its functional requirements. 

# **1.4.2 Proposed Solution Approach** 

To achieve these objectives cleanly and modularly, TravelBag adopts a multi-service architecture:

<!-- Original PDF page 20; printed page 18 -->

![Original page 20](../images/chapter_1_p016-020/page_020.png)

- **Client Application:** Built with Expo and React Native using route-based navigation and feature-specific modules for trips, places, memories, friends, social feed, and notifications. 

- **Core Business Backend & FeedService:** Implemented with ASP.NET Core. The core API enforces authentication, role-based access rules, and optimistic concurrency for trip edits, while FeedService operates as a dedicated service for candidate generation, weighted scoring, diversity reranking, and cursor-paged feed delivery. 

- **Persistence & Media Storage:** Uses MongoDB for application entities (users, embedded trip aggregates, social posts, notifications, and media metadata) and cloud object storage (Cloudflare R2) via pre-signed upload sessions, decoupled from background image-variant generation. 

- **Asynchronous & External Integrations:** Integrates Google Places behind the backend API for place autocomplete and details, RabbitMQ for queued media and push jobs, Kafka and ClickHouse for behavior-event processing and feed aggregates, and Firebase Cloud Messaging for optional push delivery. 

# **1.5 Chapter Summary** 

This chapter established the practical motivation behind TravelBag, identified the intended user roles and five core functional problems to address, compared the system with three existing applications to highlight the integration gap between trip journaling and social feed discovery, and outlined the thesis objectives alongside the proposed technical approach. The next chapter presents the technical background and core frameworks used to implement the system.
