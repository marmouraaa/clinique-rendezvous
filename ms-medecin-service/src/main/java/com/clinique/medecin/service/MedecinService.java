package com.clinique.medecin.service;

import com.clinique.medecin.entity.Creneau;
import com.clinique.medecin.entity.Medecin;
import com.clinique.medecin.repository.CreneauRepository;
import com.clinique.medecin.repository.MedecinRepository;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.Optional;

@Service
public class MedecinService {

    private final MedecinRepository medecinRepository;
    private final CreneauRepository creneauRepository;

    public MedecinService(MedecinRepository medecinRepository,
                          CreneauRepository creneauRepository) {
        this.medecinRepository = medecinRepository;
        this.creneauRepository = creneauRepository;
    }

    @Transactional(readOnly = true)
    public List<Medecin> findAll() {
        return medecinRepository.findAllWithCreneaux();
    }

    @Transactional(readOnly = true)
    public Optional<Medecin> findById(Long id) {
        return medecinRepository.findByIdWithCreneaux(id);
    }

    @Transactional(readOnly = true)
    public boolean existsById(Long id) {
        return medecinRepository.existsById(id);
    }

    @Transactional
    public Medecin save(Medecin medecin) {
        return medecinRepository.save(medecin);
    }

    @Transactional(readOnly = true)
    public List<Creneau> findCreneauxByMedecinId(Long medecinId) {
        return creneauRepository.findByMedecinId(medecinId);
    }

    @Transactional
    public Creneau addCreneau(Long medecinId, Creneau creneau) {
        Medecin medecin = medecinRepository.findById(medecinId)
                .orElseThrow(() -> new RuntimeException("Médecin introuvable : " + medecinId));
        creneau.setMedecin(medecin);
        return creneauRepository.save(creneau);
    }

    /** Appelé par ms-rendezvous-service. Vide si le créneau n'existe pas chez ce médecin. */
    @Transactional
    public Optional<Creneau> setDisponibilite(Long medecinId, Long creneauId, boolean disponible) {
        Optional<Creneau> creneau = creneauRepository.findByIdAndMedecinId(creneauId, medecinId);
        creneau.ifPresent(c -> c.setDisponible(disponible));
        return creneau;
    }
}
