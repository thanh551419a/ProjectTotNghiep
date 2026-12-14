# Introduction

Source: `E1_DoAnTotNghiep.pdf`; original PDF pages 13–15.

<!-- Original PDF page 13; printed page 11 -->

![Original page 13](../images/introduction_p013-015/page_013.png)

# **Introduction** 

## **Context and Motivation** 

In recent years, personal and group travel has grown alongside the widespread adoption of smartphones and mobile internet services. Travelers increasingly rely on digital tools not only to search for destinations and organize daily itineraries, but also to coordinate plans with companions and record memories during a trip. However, these activities are frequently split across separate applications—such as note-taking apps, maps, messaging tools, and social networks—making it harder to keep trip plans synchronized with on-trip experiences and shared memories. 

Applying modern mobile, backend, and data-processing technologies offers an effective way to unify these workflows into a single platform. In particular, combining real-time place search, role-based collaboration, asynchronous media processing, and personalized feed ranking can support both trip planning and post-trip sharing. 

## **Objectives and System Overview** 

This thesis presents the design, implementation, and functional evaluation of TravelBag, an integrated travel-planning and social trip-journaling application. The system serves both individual travelers and groups planning or taking trips together through a mobile client (built with Expo and React Native), an ASP.NET Core business backend, and supporting data and media services. 

A key highlight of TravelBag is its combination of collaborative itinerary management and social discovery: the application integrates provider-backed place search (Google Places) to support itinerary editing, asynchronous background workers for photo processing and notifications, and a dedicated FeedService that ranks published trip recaps in the social feed. 

Specifically, this thesis pursues three main objectives: 

- O1: Specify the needs and requirements for an integrated travel-planning and travel-journaling system. 

- O2: Design and implement the TravelBag system.

<!-- Original PDF page 14; printed page 12 -->

![Original page 14](../images/introduction_p013-015/page_014.png)

- O3: Assess whether the implemented system satisfies its functional requirements. 

# **Scope and Thesis Organization** 

The scope of this thesis covers the TravelBag client application, the core business API, the social feed ranking service, persistent data and media storage flows, and the supporting integrations required for the core user journeys, focusing on: 

1. Analyzing the problem context, target users, and existing travel-planning systems. 

2. Presenting the technical foundations, frameworks, and architectural components used in the system. 

3. Specifying functional and non-functional requirements, use cases, system architecture, data models, and database design. 

4. Implementing and deploying the mobile application, backend services, media and notification pipelines, and feed ranking service. 

5. Conducting requirement-based functional testing and evaluating the system's results and limitations. 

The remainder of this thesis is organized as follows: 

- Chapter 1 – Problem Context and Existing Systems establishes the problem background, intended users, related systems, and project objectives. 

- Chapter 2 – Technical Background introduces the mobile, backend, storage, and supporting technologies adopted in TravelBag. 

- Chapter 3 – Requirements and System Design specifies the actors, glossary, functional and non-functional requirements, use cases, system architecture, data models, sequence diagrams, database schema, and access-control rules. 

- Chapter 4 – Implementation details the supporting tools, cloud deployment, client application screens, and core backend workflows. 

- Chapter 5 – Testing and Evaluation describes the test method and environment and evaluates the system against its functional requirements. 

- Conclusion and Future Work summarizes the achieved outcomes against the objectives and outlines directions for future improvement.

<!-- Original PDF page 15; printed page 13 -->

![Original page 15](../images/introduction_p013-015/page_015.png)

This report aims not only to deliver a practical software solution for collaborative travel planning and journaling, but also to establish an extensible architectural foundation for future enhancements in travel-oriented social platforms.
