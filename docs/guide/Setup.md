# Guided practice

Extract the whole package in a new writable local folder. Open Studio and choose Guided walkthrough.
For a supervised first trial, give the assistant Walkthrough.md and Feedback.md.
Ask for the guide check phrase. If the assistant cannot read the guide, attach
it in chat or use the printed instructions. Spoken guidance needs no connector.
The optional checkbox writes only a predefined milestone to Current-step.txt.
Close child windows to reach it. Off and normal exit reset it to Offline.
A crash or a failed write can leave stale text. Use one session and job at a time.
The app stores fictional records unencrypted in the user's local application
data under PictureFrameStudio/GuidedPractice. Use the same account for resume.
Do not share this folder, the database or a used installation.

## Optional local MCP client

For an already trusted client supporting stdio, use the absolute path to
mcp/GuideMcp (mcp/GuideMcp.exe on Windows) inside the extracted package as the executable, no arguments.
The client starts the process. There is no listener, credential or tunnel.
The three read-only tools are practice_guide, feedback_template and practice_step.
They expose two embedded documents and a validated milestone only. This limits
these tools, not other computer or file permissions an assistant might have.
The client can send results to its provider. Get permission before connecting.

[Dot local files](https://help.openai.com/en/articles/20001530-getting-started-with-your-dot)
and [ChatGPT custom apps](https://help.openai.com/en/articles/12584461-connecting-custom-mcp-servers-in-chatgpt)
are separate capabilities. Direct stdio access from a dot in voice mode is
unverified. This package registers nothing. A voice session on a phone should
use spoken updates unless file access is independently confirmed.
