
import { request } from "./auth";

export function getQuests() {
    return request("/api/quests");
}

export function getQuest(id) {
    return request(`/api/quests/${id}`);
}

export function createQuest(title, description, deadline) {
    return request("/api/quests", {
        method: "POST",
        body: JSON.stringify({
            title,
            description,
            deadline: deadline
                ? `${deadline}T12:00:00`
                : null
        })
    });
}

export function completeQuest(id) {
    return request(`/api/quests/${id}/complete`, {
        method: "POST"
    });
}
