# Travia

A free quiz game in Somali for Android. It works fully offline: no account, no ads, no tracking, and the app does not even ask for internet permission.

* A journey of 30 levels with a camel, 300 questions: Juqraafi, Islaam, Adduunka, Dhaqan
* Daily quiz, 60-second rush, endless survival
* Coins, helpers, player levels, daily streak, badges, camel outfits

## For the owner

| I want to | Do this |
|---|---|
| Change questions | Edit [`suaalo.txt`](Assets/Travia/Resources/Text/suaalo.txt), help in [docs/SUAALO.md](docs/SUAALO.md) |
| Change other texts | Edit [`qoraallo.txt`](Assets/Travia/Resources/Text/qoraallo.txt), only the part after `=` |
| Open the project | Unity 6000.7.1f1 with Android support, then press Play in `Assets/Travia/Main.unity` |
| Make the phone app | In Unity: **Travia > Build phone app (APK)**. The file is `Builds/Travia.apk` |
| Test the rules and the questions | `dotnet test tools/tests` (no Unity needed), also done by GitHub after every push |
| Play the whole app automatically | `tools/unity.sh play -runTests -testPlatform PlayMode`. Pictures land in `Builds/Shots` |

GitHub can also build the app and play it through in the real Unity (Actions > Build app > Run workflow) once the owner has added the secrets `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` under Settings > Secrets and variables > Actions. Signing keys never belong in this repository.

## Rights

© 2026 HashimMyAPK. All rights reserved, see [LICENSE](LICENSE). The font Baloo 2 has its own free license ([OFL](Assets/Travia/Licenses/Baloo2-OFL.txt)). The 3D models, pictures, sounds and music were made for this game.
