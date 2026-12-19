# Lighthouse UART console debugger

Vive Tracker 3, and many tracked devices after 2022 +/- has a hidden debug console. This console can be also accessed through an hardware UART. Tundra has these pins exposed on their dev boards.
Debug console wasn't turned on during the first release of the Valve Index Knuckles, after a update it's enabled.

Currently tested on:
Valve Index HMD
Valve Index Knuckles
HTC Vive Trackers 3
Tundra Trackers
Pimax 8KX hmd tracker.

<img width="1113" height="626" alt="WindowsTerminal_EAJAojHx4i" src="https://github.com/user-attachments/assets/fd391626-a8bf-43a9-856e-35d2b077ece7" />

Some extra's in here, when calling the battery command on the Tundra Tracker, this program automaticly translate the raw hex values into data, following the datasheet from the battery charger.


# Building
Clone the repo and add the dependency HIDLibrary. It's not the best library but does it's job.

# Notes
No AI involved, I kept this tool private for a while. This process was done by manually reversing engineering and poking around USB endpoints and getting back results. Sending packages back and getting a response, I was able to create this tool.
