# ISPvu measurement methodology

ISPvu records observations from a user's device to named destinations. A result does not, by itself, identify the cause of poor performance.

## Throughput

The desktop engine uses Cloudflare's published `__down` and `__up` speed-test endpoints. The browser uses the equivalent endpoints provided by the deployed ISPvu API. Tests transfer a known number of bytes and calculate megabits per second from monotonic elapsed time.

Default desktop data use is approximately 12 MB per completed test: 10 MB down and 2 MB up. The browser test uses approximately 9 MB. Operators can change the desktop sample sizes within enforced limits.

## Latency and jitter

ISPvu takes five small response-time samples. Displayed latency is their median. Jitter is the average absolute difference between consecutive samples. Browser timing includes browser and local machine overhead.

## Service reachability

Google, YouTube, Netflix, Amazon and Microsoft checks measure HTTP reachability and response time. They are not throughput tests and do not claim to measure the capacity of those platforms.

## Summaries

- Average and median calculations use successful samples.
- Plan delivery is observed download throughput divided by the configured plan speed.
- Target compliance is the share of successful samples meeting the configured percentage of the plan.
- Sampled availability is successful scheduled samples divided by all scheduled samples recorded.
- Failed measurements are retained and are not silently converted into zero-speed successes.

## Integrity

The local agent serializes each finalized result, joins it with the prior record hash, and stores a SHA-256 hash. Editing or removing an older record breaks verification of the subsequent chain. This is tamper-evident, not legally conclusive or impossible to manipulate by a device administrator.

## Important influences

Local Wi-Fi conditions, VPNs, proxies, other traffic, device load, power-saving modes, browser throttling, test-server load and routing can affect observations. ISPvu therefore encourages repeated measurements and presents sample counts with summaries.

