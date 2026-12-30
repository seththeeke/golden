# Playbook: Add a Platform Service

Status: Playbook. Implements `docs/standards/platform-services.md` for a new outside dependency.

## Steps

1. Name the service and define its interface in `game/Assets/Scripts/Core/Services/I<Service>.cs`, including `ServiceStatus Status { get; }`. Methods that can be slow return without blocking the frame (callbacks or polling a result object).
2. Write the offline implementation in `Golden.Runtime` and the fake beside the tests. Each records failures in `Status` instead of throwing into gameplay code.
3. Write one contract suite, `Tests/EditMode/Services/<Service>Contract.cs`, and run it against the offline implementation and the fake.
4. When a platform implementation exists (Steam), write it in its platform assembly and run the same contract suite against it in the integration tier.
5. Construct it in `GameRoot` only, with the selection rules of `docs/standards/platform-services.md` section 3.
6. Show it in the developer tools' service list with its status.
7. Add its row to `docs/standards/platform-services.md` section 2.
