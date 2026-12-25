# Cover Letter — English (Gameplay / C++ Game Programmer)

**Cao Minh Thanh**  
Ha Dong, Hanoi, Vietnam  
Email: thanh551419a@gmail.com | Phone: [+84 XXX XXX XXX]  
GitHub: https://github.com/thanh551419a  
Google Play (Live Release): https://play.google.com/store/apps/details?id=com.volleyace.sports2d&hl=vi  

Dear Hiring Team at **[Company / Studio Name]**,

I am writing to apply for the **[C++ Game Programmer / Gameplay Programmer / Fresher-Junior Game Developer]** position in Hanoi. As an Information Technology student at PTIT, a Game Developer Collaborator at CDIT, and the core gameplay architect behind **Volley Ace 2D** (currently live on Google Play Store), I bring hands-on experience designing deterministic C++ gameplay cores, custom 2D physics solvers, and clean OOP architectures.

When building **Volley Ace 2D**, rather than coupling game rules and ball physics inside engine UI scripts, I originally prototyped in **Axmol (C++20 Cocos2d-x)** and extracted the entire gameplay layer into a zero-engine **C++20 Sparse-Set ECS simulation library**. By separating persistent `ComponentStorage` (15 pools) from per-tick `IntentStorage` (3 pools), the 16-step deterministic 60 Hz pipeline runs at **1.134 µs/tick** (827x real-time in headless runs). Along the way, I implemented analytical parabolic ball trajectories, rule-based volleyball AI, and swept net-collision clamping after spending hours tracking down an infinite velocity sign-flip reflection bug on thin net AABB boundaries. The native C++ core compiles via CMake and Android NDK into Windows `.dll` and Android ARM64 `.so` binaries powering the released Google Play version.

In parallel, as a **Game Developer Collaborator at CDIT**, I served as the core programmer alongside a Game Designer on **Contrast**, an educational puzzle-platformer gamifying university optical physics experiments (*Newton's Rings*). Because standard black-box 2D physics produced unpredictable depenetration behavior during mid-overlap color switches, I disabled built-in `Physics2D` and built a custom deterministic AABB collision, `< 50%` shallow-axis overlap escape, and moving-platform carrier system from scratch in C#, while maintaining compatibility across Unity 6 and Unity 2019.4 LTS and integrating enterprise `TrackingLogSDK` telemetry.

My strongest technical assets are **C++ fundamentals, Data Structures & Algorithms, 2D gameplay math, and disciplined system architecture**—skills I am eager to demonstrate in your technical coding assessment and engineering interview. I am based in Hanoi and available to interview at your convenience.

Thank you for your time and consideration.

Sincerely,  
**Cao Minh Thanh**
