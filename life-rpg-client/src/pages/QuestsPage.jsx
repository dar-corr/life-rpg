
import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";

import {
    getQuests,
    getQuest,
    createQuest,
    completeQuest
} from "../api/quests";

export default function QuestsPage() {
    const navigate = useNavigate();

    const [quests, setQuests] = useState([]);
    const [selectedQuest, setSelectedQuest] = useState(null);

    const [title, setTitle] = useState("");
    const [description, setDescription] = useState("");
    const [deadline, setDeadline] = useState("");

    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState("");

    function handleError(err) {
        if (err.status === 401) {
            navigate("/login", { replace: true });
        } else {
            setError(err.message);
        }
    }

    async function refreshQuests() {
        const data = await getQuests();
        setQuests(data);
    }

    useEffect(() => {
        let cancelled = false;

        getQuests()
            .then(data => {
                if (!cancelled) setQuests(data);
            })
            .catch(err => {
                if (!cancelled) {
                    if (err.status === 401) {
                        navigate("/login", { replace: true });
                    } else {
                        setError(err.message);
                    }
                }
            })
            .finally(() => {
                if (!cancelled) setLoading(false);
            });

        return () => {
            cancelled = true;
        };
    }, [navigate]);

    async function handleCreate(e) {
        e.preventDefault();
        setError("");
        setSaving(true);

        try {
            const quest = await createQuest(
                title.trim(),
                description.trim(),
                deadline
            );

            setTitle("");
            setDescription("");
            setDeadline("");

            await refreshQuests();
            setSelectedQuest(await getQuest(quest.id));
        } catch (err) {
            handleError(err);
        } finally {
            setSaving(false);
        }
    }

    async function handleSelect(id) {
        setError("");

        try {
            const quest = await getQuest(id);
            setSelectedQuest(quest);
        } catch (err) {
            handleError(err);
        }
    }

    async function handleComplete() {
        if (!selectedQuest) return;

        setError("");
        setSaving(true);

        try {
            await completeQuest(selectedQuest.id);
            setSelectedQuest(
                await getQuest(selectedQuest.id)
            );
            await refreshQuests();
        } catch (err) {
            handleError(err);
        } finally {
            setSaving(false);
        }
    }

    if (loading) return <p>Загрузка квестов...</p>;

    return (
        <main>
            <h1>Журнал квестов</h1>

            <p><Link to="/dashboard">К персонажу</Link></p>

            <h2>Новый квест</h2>

            <form onSubmit={handleCreate}>
                <div>
                    <label htmlFor="quest-title">Название</label>
                    <input
                        id="quest-title"
                        value={title}
                        onChange={e => setTitle(e.target.value)}
                        maxLength={150}
                        required
                    />
                </div>

                <div>
                    <label htmlFor="quest-description">
                        Описание
                    </label>
                    <textarea
                        id="quest-description"
                        value={description}
                        onChange={e => setDescription(e.target.value)}
                        maxLength={4000}
                    />
                </div>

                <div>
                    <label htmlFor="quest-deadline">
                        Дедлайн (необязательно)
                    </label>
                    <input
                        id="quest-deadline"
                        type="date"
                        value={deadline}
                        onChange={e => setDeadline(e.target.value)}
                    />
                </div>

                <button type="submit" disabled={saving}>
                    {saving ? "Сохранение..." : "Принять квест"}
                </button>
            </form>

            {error && <p role="alert">Ошибка: {error}</p>}

            <h2>Мои квесты</h2>

            {quests.length === 0 ? (
                <p>Пока нет ни одного квеста.</p>
            ) : (
                <ul>
                    {quests.map(quest => (
                        <li key={quest.id}>
                            <button
                                type="button"
                                onClick={() => handleSelect(quest.id)}
                            >
                                {quest.title} — {quest.status}
                            </button>
                        </li>
                    ))}
                </ul>
            )}

            {selectedQuest && (
                <section>
                    <h2>{selectedQuest.title}</h2>

                    <p>
                        {selectedQuest.description ||
                            "Описание отсутствует."}
                    </p>

                    <p>Статус: {selectedQuest.status}</p>

                    <p>
                        Принят: {new Date(
                            selectedQuest.acceptedAt
                        ).toLocaleDateString("ru-RU")}
                    </p>

                    {selectedQuest.deadline && (
                        <p>
                            Дедлайн: {new Date(
                                selectedQuest.deadline
                            ).toLocaleDateString("ru-RU")}
                        </p>
                    )}

                    {selectedQuest.status === "Active" && (
                        <button
                            onClick={handleComplete}
                            disabled={saving}
                        >
                            Завершить квест
                        </button>
                    )}

                    {selectedQuest.status === "Completed" && (
                        <p>Квест выполнен!</p>
                    )}
                </section>
            )}
        </main>
    );
}
